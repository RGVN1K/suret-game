using Suret.Core;
using Suret.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Suret.Game
{
    /// <summary>
    /// The bridge between Unity and the rules. It feeds the rules at a steady sixty steps a second,
    /// whatever the screen does, shows what they answer, and decides which screen is open. No rule of the game lives here.
    /// </summary>
    public sealed class FightRunner : MonoBehaviour
    {
        // After a long hitch the game slows down for a moment instead of trying to catch up and freezing again.
        private const int MostStepsInAFrame = 5;
        private const float BotReads = 3;

        [SerializeField, Tooltip("Same number and same choices, same climb. 0 picks a new one every time.")]
        private int _seed;

        private enum Screen { Start, Fight, Shop, Road, End }

        private Rules _rules;
        private Climb _climb;
        private Fight _fight;
        private PlayerInput _input;
        private CameraRig _camera;
        private Ui _ui;
        private Hud _hud;
        private RectTransform _page;
        private RoadScreen _roads;
        private Transform _world;
        private ArenaView _arena;
        private GroundView _ground;
        private HeroView _hero;
        private FoesView _foes;
        private EffectsView _effects;
        private WaterView _water;
        private Texture2D _cursor;
        private readonly SheetShelf _shelf = new SheetShelf();
        private Screen _screen = Screen.Start;
        private float _behind, _clock, _waited;
        private bool _paused;
        private bool _botPlays;
        private bool _toldWeakSpot;

        public bool BotPlays => _botPlays;

        /// <summary>Starts without waiting for a key and climbs again and again. Used from the Suret menu of the editor.</summary>
        public void LetTheBotPlay() => _botPlays = true;

        private void Start()
        {
            _rules = RulesJson.Read(Resources.Load<TextAsset>("suret-rules").text);
            _input = new PlayerInput();
            _camera = new CameraRig(Camera.main);
            _ui = new Ui();
            _cursor = Shapes.Cursor();
            _hud = new Hud(_ui);
            _page = Ui.NewPage("Screens", 1);
            var events = new GameObject("Events", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            NewClimb();
            _hud.ShowPanel("Suret", "WASD walk     Mouse aim     Space step     Left click or Q charge\nThe knight swings by himself.\n\nPress Enter");
        }

        private void NewClimb()
        {
            _climb = new Climb(_rules, new Loadout(_rules, "knight"), _seed != 0 ? _seed : Random.Range(1, int.MaxValue));
            BeginFight();
        }

        private void BeginFight()
        {
            Ui.Clear(_page);
            _fight = _climb.StartFight();
            _toldWeakSpot = false;
            _behind = 0;
            _paused = false;
            _input.Forget();

            if (_world != null)
            {
                _world.gameObject.SetActive(false);   // destroying waits for the end of the frame, hiding does not
                Destroy(_world.gameObject);
                Resources.UnloadUnusedAssets();   // the pictures the last round drew for itself
            }
            _world = new GameObject("World").transform;
            _arena = View<ArenaView>("Arena");
            _ground = View<GroundView>("Ground");
            _hero = View<HeroView>("Hero");
            _foes = View<FoesView>("Foes");
            _effects = View<EffectsView>("Effects");
            _water = View<WaterView>("Water");
            _arena.Show(_fight);
            _ground.Show(_fight);
            _hero.Show(_fight.Hero, _climb.Loadout.WeaponId, _shelf);
            _foes.Show(_shelf, _fight);
            _effects.Show();
            _water.Show(_fight);
            _hud.Begin(_fight);
        }

        private T View<T>(string name) where T : Component
        {
            var view = new GameObject(name).AddComponent<T>();
            view.transform.SetParent(_world, false);
            return view;
        }

        private void Update() => Advance(Time.deltaTime);

        /// <summary>Moves the game on by this many seconds. Unity calls it every frame; the picture tool calls it when no frame comes.</summary>
        public void Advance(float seconds)
        {
            _input.Read();
            _waited += seconds;
            var goesOn = _input.AgainPressed || _botPlays && (_screen == Screen.Start || _waited > BotReads);
            switch (_screen)
            {
                case Screen.Start when goesOn:
                    _hud.HidePanel();
                    _input.Forget();
                    Open(Screen.Fight);
                    break;
                case Screen.End when goesOn:
                    NewClimb();
                    Open(Screen.Fight);
                    break;
                case Screen.Shop when _botPlays && goesOn:
                    Bot.Shop(_climb);
                    OpenRoads();
                    break;
                case Screen.Road when _botPlays && goesOn:
                    _waited = 0;
                    _roads.PressFirst();
                    break;
                case Screen.Fight:
                    if (_input.PausePressed) Pause(!_paused);
                    if (_paused) break;
                    _clock += seconds;
                    RunTheRules(seconds);
                    break;
            }
            DrawTheArena();
        }

        private void Open(Screen screen)
        {
            _screen = screen;
            SetCursor(screen == Screen.Fight);
            _waited = 0;
        }

        private void DrawTheArena()
        {
            _arena.Draw(_fight, _clock);
            _ground.Draw(_fight, _clock);
            var aims = _screen == Screen.Fight && !_paused && !_botPlays;
            _hero.PointAt(aims ? (float?)PlayerInput.AimOf(_fight.Hero, _camera) : null);
            _hero.Draw(_fight.Hero, _fight.Now.MaxHp, Between, _clock);
            _foes.Draw(_fight, Between, _clock);
            _water.Draw(_fight, _clock);
            _effects.Draw(_clock);
            _hud.Draw(_fight, _clock);
            _camera.Update(_screen == Screen.Fight && !_paused ? _effects.Shake : 0);
        }

        /// <summary>How far the picture is between the last two steps, 0 to 1.</summary>
        private float Between => _fight.Phase == FightPhase.Fighting ? Mathf.Clamp01(_behind / (float)Fight.StepTime) : 1;

        private void RunTheRules(float seconds)
        {
            _behind = Mathf.Min(_behind + seconds, MostStepsInAFrame * (float)Fight.StepTime);
            while (_behind >= Fight.StepTime && _fight.Phase == FightPhase.Fighting)
            {
                _behind -= (float)Fight.StepTime;
                _hero.Remember(_fight.Hero);
                _foes.Remember(_fight.Foes);
                var casts = _fight.Hero.Casts;
                _fight.Step(_botPlays ? Bot.Play(_fight) : _input.Take(_fight.Hero, _camera));
                if (_fight.Hero.Casts != casts) _hero.SwingNow(_fight.Hero.Casts, _clock);
                foreach (var happening in _fight.Happenings) Tell(happening);
            }
            if (_fight.Phase == FightPhase.Won) OpenShop();
            else if (_fight.Phase == FightPhase.Lost) End("The knight has fallen", "In round " + _climb.Round + ", " + _hud.PlaceName(_climb).ToLowerInvariant() + ".");
        }

        private void OpenShop()
        {
            Open(Screen.Shop);
            new ShopScreen(_ui, _page, _climb, _fight.Goal, OpenRoads).Draw();
        }

        private void OpenRoads()
        {
            Open(Screen.Road);
            _roads = new RoadScreen(_ui, _page, _climb, OpenShop, Go);
            _roads.Draw();
        }

        private void Go(RoadChoice road)
        {
            _climb.Go(road);
            if (_climb.Phase == ClimbPhase.RoadEnds)
            {
                Ui.Clear(_page);
                End("The pass is open", "What waits higher up is not here yet.");
                return;
            }
            BeginFight();
            Open(Screen.Fight);
        }

        private void End(string title, string story)
        {
            Open(Screen.End);
            _hud.ShowPanel(title, story + "\n" + _climb.Kills + " foes     " + Mathf.FloorToInt((float)_climb.Gold) + " gold\n\nPress Enter to climb again");
        }

        private void Tell(Happening what)
        {
            _effects.Tell(what, _fight, _clock);
            switch (what.Kind)
            {
                case HappeningKind.FoeHit: _foes.Flash(what.Foe, _clock); break;
                case HappeningKind.FoeDied: _foes.Fall(what.Foe, _clock); break;
                case HappeningKind.BossCalled:
                    var called = _rules.GateBoss(what.Blow);
                    _hud.Say(called.Name.En + "! " + called.Tip.En, _clock, 5);
                    break;
                case HappeningKind.WeakSpotOpen when !_toldWeakSpot:
                    _toldWeakSpot = true;
                    _hud.Say("Its weak spot is open! Hits land 60% harder", _clock);
                    break;
                case HappeningKind.BossEnraged: _hud.Say(RageText(what.Blow), _clock); break;
                case HappeningKind.AttackPlanned: _hud.Say(AttackText(what), _clock); break;
                case HappeningKind.ChestAppeared: _hud.Say("A chest has appeared", _clock); break;
                case HappeningKind.ChestGold: _hud.Say("There was gold in the chest", _clock); break;
                case HappeningKind.ChestHealing: _hud.Say("There was healing in the chest", _clock); break;
                case HappeningKind.ChestLightning: _hud.Say("There was lightning in the chest", _clock); break;
                case HappeningKind.FireWentOut: _hud.Say("The holy fire went out", _clock); break;
                case HappeningKind.GoalDone:
                    var gift = _climb.Road.Gift;
                    _hud.Say(_rules.Tasks[_fight.Goal.Task].Name.En + " done" + (gift == null ? "" : ": " + RoadScreen.GiftText(gift, _climb.Round)), _clock);
                    break;
            }
        }

        private static string RageText(string boss) =>
            boss == "troll" ? "The Troll has gone mad: every blow tears out rock"
            : boss == "weaver" ? "The Weaver is closing the edges with webs"
            : "Its furnace overflowed: the ground is splitting";

        private static string AttackText(Happening what)
        {
            switch (what.Plan + " " + what.Blow)
            {
                case "ring goblin": return "A horde of goblins surrounds you";
                case "flank wolf": return "Wolves are forming a ring";
                case "side wolf": return "A pack of wolves";
                case "side bomber": return "Firebombers are coming";
                case "side ram": return "Rams are stamping their hooves";
                default: return "Archers have lined up";
            }
        }

        /// <summary>In a fight the cursor must be found at a glance. In the menus the usual arrow is better.</summary>
        private void SetCursor(bool fighting) => Cursor.SetCursor(fighting ? _cursor : null, fighting ? new Vector2(_cursor.width, _cursor.height) / 2 : Vector2.zero, CursorMode.Auto);

        private void Pause(bool paused)
        {
            _paused = paused;
            SetCursor(!paused);
            if (paused) _hud.ShowPanel("Paused", "Press P to go on");
            else _hud.HidePanel();
        }
    }
}
