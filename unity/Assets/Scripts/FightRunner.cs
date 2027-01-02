using System.Linq;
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

        private enum Screen { Home, Tree, Fight, Shop, Road, End }

        private Rules _rules;
        private Wardrobe _wardrobe;
        private Speakers _sounds;
        private MusicPlayer _music;
        private SaveFile _file;
        private Saves _saves;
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
        private WarningView _warnings;
        private KeeperView _keepers;
        private HeroView _hero;
        private FoesView _foes;
        private EffectsView _effects;
        private HeroThings _things;
        private SkillView _skills;
        private SinView _sin;
        private WaterView _water;
        private Texture2D _cursor;
        private readonly SheetShelf _shelf = new SheetShelf();
        private Screen _screen = Screen.Home;
        private float _behind, _clock, _waited;
        private bool _paused;
        private bool _botPlays;
        private bool _toldWeakSpot;

        public bool BotPlays => _botPlays;

        /// <summary>Starts without waiting for a key and climbs again and again. Used from the Suret menu of the editor.</summary>
        public void LetTheBotPlay()
        {
            _botPlays = true;
            _file = new SaveFile(null);
            _saves = new Saves();
            NewClimb();
        }

        private void Start()
        {
            _rules = RulesJson.Read(Resources.Load<TextAsset>("suret-rules").text);
            _wardrobe = WardrobeFile.Read();
            _input = new PlayerInput();
            _camera = new CameraRig(Camera.main);
            var book = SoundBook.Read(Resources.Load<TextAsset>("suret-sounds").text);
            _sounds = Speakers.Put(book);
            _music = MusicPlayer.Put(book);
            FindAnyObjectByType<AudioListener>().gameObject.AddComponent<Ears>();
            _ui = new Ui { Sounds = _sounds };
            _cursor = Shapes.Cursor();
            _hud = new Hud(_ui);
            _page = Ui.NewPage("Screens", 1);
            var events = new GameObject("Events", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            _file = new SaveFile(SaveFile.UsualPath);
            _saves = _file.Read();
            GoHome();
        }

        private void Save() => _file.Write(_saves);

        private void GoHome()
        {
            TakeTheWorldDown();
            Open(Screen.Home);
            new HomeScreen(_ui, _page, _rules, _saves, NewClimb, GoOn, OpenTree, Save).Draw();
        }

        private void OpenTree()
        {
            TakeTheWorldDown();
            Open(Screen.Tree);
            new TreeScreen(_ui, _page, _rules, _saves, _saves.LastHero, GoHome, NewClimb, Save).Draw();
        }

        private void NewClimb()
        {
            _climb = new Climb(_rules, _saves.Equip(_rules, _saves.LastHero), _seed != 0 ? _seed : Random.Range(1, int.MaxValue));
            BeginFight();
        }

        /// <summary>A climb that was left goes on: at its shop, or at the start of the fight that was not finished.</summary>
        private void GoOn()
        {
            _climb = Climb.Read(_rules, _saves.Run);
            if (_climb.Phase == ClimbPhase.Resting) OpenShop();
            else BeginFight();
        }

        /// <summary>Written at every stop, so the game can be closed at any moment. A fight that was left begins again.</summary>
        private void KeepTheClimb()
        {
            if (_climb == null || _climb.Phase != ClimbPhase.Resting && _climb.Phase != ClimbPhase.Fighting) return;
            _saves.Run = _climb.Write();
            Save();
        }

        private void OnApplicationQuit()
        {
            if (_screen == Screen.Shop || _screen == Screen.Road) KeepTheClimb();
        }

        private void BeginFight()
        {
            Ui.Clear(_page);
            TakeTheWorldDown();
            KeepTheClimb();
            _fight = _climb.StartFight();
            _toldWeakSpot = false;
            _behind = 0;
            _paused = false;
            _input.Forget();

            _world = new GameObject("World").transform;
            _arena = View<ArenaView>("Arena");
            _ground = View<GroundView>("Ground");
            _keepers = View<KeeperView>("Keepers");
            _warnings = View<WarningView>("Warnings");
            _hero = View<HeroView>("Hero");
            _foes = View<FoesView>("Foes");
            _effects = View<EffectsView>("Effects");
            _things = View<HeroThings>("Things of the hero");
            _skills = View<SkillView>("Skills");
            _sin = View<SinView>("Sin");
            _water = View<WaterView>("Water");
            _arena.Show(_fight);
            _ground.Show(_fight);
            _keepers.Show(_shelf, _fight);
            _hero.Show(_fight, new HeroDrawings(_wardrobe.Dress(_rules, _climb.Loadout.HeroId, _climb.Loadout.WeaponId, _climb.Loadout.Gear.ToDictionary(worn => worn.Key, worn => worn.Value))));
            _foes.Show(_shelf, _fight);
            _effects.Show(_climb.Loadout, _shelf.Book);
            _things.Show(_fight);
            _sin.Show();
            _water.Show(_fight);
            _hud.Begin(_fight);
            Open(Screen.Fight);
        }

        private void TakeTheWorldDown()
        {
            _fight = null;
            _hud.Hide();
            if (_world == null) return;
            _world.gameObject.SetActive(false);   // destroying waits for the end of the frame, hiding does not
            Destroy(_world.gameObject);
            _world = null;
            Resources.UnloadUnusedAssets();   // the pictures the last round drew for itself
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
            var goesOn = _botPlays && _waited > BotReads;
            switch (_screen)
            {
                case Screen.End when goesOn || _input.AgainPressed: NewClimb(); break;
                case Screen.Shop when goesOn:
                    Bot.Shop(_climb);
                    OpenRoads();
                    break;
                case Screen.Road when goesOn:
                    _waited = 0;
                    _roads.PressFirst();
                    break;
                case Screen.Fight:
                    if (_input.PausePressed) Pause(!_paused);
                    if (_paused) break;
                    _clock += seconds;
                    if (!_effects.StandsStill(seconds)) RunTheRules(seconds);
                    break;
            }
            if (_fight != null) DrawTheArena(seconds);
            MakeMusic();
        }

        private void Open(Screen screen)
        {
            _screen = screen;
            SetCursor(screen == Screen.Fight);
            _waited = 0;
        }

        private void MakeMusic()
        {
            var fights = _screen == Screen.Fight;
            _sounds.Volume = (float)_saves.Sound;
            _sounds.Listen(fights && !_paused ? _fight : null, fights && !_paused ? _climb.Road.Place : null);
            _music.Volume = (float)_saves.Music;
            _music.Muffled = _paused;
            _music.Drums = Mathf.Clamp(_climb?.Round / 5f ?? 1, .2f, 1);
            // On the summit it is still until the keeper stands.
            _music.Wanted = !fights ? "camp" : _fight.Boss != null && _fight.Boss.Alive ? _fight.IsSummit ? "guard" : "boss" : _fight.IsSummit ? null : _climb.Round > 5 ? "high" : "peak";
        }

        private void DrawTheArena(float seconds)
        {
            _arena.Draw(_fight, _clock);
            _ground.Draw(_fight, _clock);
            _keepers.Draw(_fight, _clock);
            _warnings.Draw(_fight, _clock);
            var aims = _screen == Screen.Fight && !_paused && !_botPlays;
            _hero.PointAt(aims ? (float?)PlayerInput.AimOf(_fight.Hero, _camera) : null);
            _hero.Draw(_fight.Hero, _fight.Now.MaxHp, Between, _clock);
            _foes.Draw(_fight, Between, _clock);
            _things.Draw(_fight, _clock);
            _sin.Draw(_fight, _hero, _clock);
            _water.Draw(_fight, _clock);
            _skills.Draw(_fight, _hero.Place, _clock);
            _effects.Draw(_fight, _screen == Screen.Fight && !_paused, _clock, seconds);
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
                if (_fight.Hero.Casts != casts)
                {
                    _hero.SwingNow(_fight.Hero.Casts, _clock);
                    _sounds.Swing(_climb.Loadout.WeaponId);
                }
                foreach (var happening in _fight.Happenings) Tell(happening);
            }
            if (_fight.Phase == FightPhase.Lost || _climb.Phase == ClimbPhase.Won) End();
            else if (_fight.Phase == FightPhase.Won) OpenShop();
        }

        private void OpenShop()
        {
            Open(Screen.Shop);
            KeepTheClimb();
            new ShopScreen(_ui, _page, _climb, OpenRoads, SaveAndLeave).Draw();
        }

        private void OpenRoads()
        {
            Open(Screen.Road);
            KeepTheClimb();
            _roads = new RoadScreen(_ui, _page, _climb, OpenShop, Go);
            _roads.Draw();
        }

        private void Go(RoadChoice road)
        {
            _climb.Go(road);
            BeginFight();
        }

        private void SaveAndLeave()
        {
            if (_screen != Screen.Fight) KeepTheClimb();
            GoHome();
        }

        private void End()
        {
            Open(Screen.End);
            var won = _climb.Phase == ClimbPhase.Won;
            var earned = _climb.SoulsEarned;
            var reward = _saves.Close(_rules, _climb);
            Save();
            Ui.Clear(_page);
            _ui.Backdrop(_page, new Color(.05f, .04f, .07f, .78f));
            var top = won ? 236f : 0;
            var box = _ui.Framed(_page, 290, won ? 30 : 150, 700, 400 + top, Ui.Gold, new Color32(20, 16, 25, 255)).transform;
            if (won) _ui.Picture(box, 58, 12, 580, 230, "won_" + _climb.Loadout.HeroId);
            var keeper = _rules.Boss(_climb.SummitBoss);
            _ui.Title(box, 20, top + 16, 656, 56, 42, Ui.Paper, won ? keeper.Name.En + " is dead" : "The " + _hud.PlaceName(_climb).ToLowerInvariant() + " beat you", TextAnchor.UpperCenter);
            _ui.Body(box, 60, top + 74, 576, 72, 19, Ui.Paper, (won ? keeper.Epitaph : _rules.FarewellAt(_climb.Round)).En, TextAnchor.UpperCenter);
            _ui.Body(box, 20, top + 152, 656, 26, 17, Ui.Dim, (won ? "" : "Stop " + _climb.Round + "     ") + _climb.Kills + " foes     " + Mathf.FloorToInt((float)_climb.Gold) + " gold", TextAnchor.UpperCenter);
            _ui.Title(box, 20, top + 180, 656, 44, 34, Ui.Soul, "+" + reward.Souls + " souls", TextAnchor.UpperCenter);
            _ui.Body(box, 20, top + 224, 656, 24, 15, Ui.Dim, reward.Souls < earned ? "Your hero cannot hold more souls." : "You have " + _saves.Of(_climb.Loadout.HeroId).Souls + " to spend.", TextAnchor.UpperCenter);
            if (reward.Rune != null)
                _ui.Bold(box, 20, top + 256, 656, 26, 18, Ui.Rarity(reward.RuneRarity), _rules.Rarities[reward.RuneRarity].Name.En + ": " + _rules.Runes[reward.Rune].Name.En
                    + (reward.SoulsForRune > 0 ? ". You have a better one, it broke into " + reward.SoulsForRune + " souls" : ". Choose it on the home screen"), TextAnchor.UpperCenter);
            _ui.Button(box, 30, top + 318, 200, 50, "Again", NewClimb, true, 19);
            _ui.Button(box, 248, top + 318, 200, 50, "Spend souls", OpenTree, false, 19);
            _ui.Button(box, 466, top + 318, 200, 50, "Home", GoHome, false, 19);
        }

        private void Tell(Happening what)
        {
            var isShown = _skills.Tell(what, _fight, _clock);
            _effects.Tell(what, _fight, _clock, isShown);
            _warnings.Show(what, _clock);
            if (!isShown && EffectsView.ThrowsEarth(what)) _warnings.Show(new Happening { Kind = HappeningKind.RockLanded, Fall = FallKind.Rock, X = what.X, Y = what.Y, Value = what.Value }, _clock);
            _sounds.Hear(what, _climb.Loadout.HeroId, _climb.Loadout.WeaponId);
            switch (what.Kind)
            {
                case HappeningKind.FoeHit: _foes.Flash(what.Foe, _clock); break;
                case HappeningKind.FoeDied: _foes.Fall(what.Foe, _clock); break;
                case HappeningKind.BossCalled:
                    var called = _rules.Boss(what.Blow);
                    _hud.Say(called.Name.En + "! " + called.Tip.En, _clock, 5);
                    break;
                case HappeningKind.WeakSpotOpen when !_toldWeakSpot:
                    _toldWeakSpot = true;
                    Note("weakspot");
                    break;
                case HappeningKind.BossEnraged: _hud.Say(_rules.Boss(what.Blow).Rage is var rage && rage.Count > 0 ? rage[Mathf.Min(what.Foe.Phase, rage.Count) - 1].En : "", _clock); break;
                case HappeningKind.SkillUsed: _hero.SkillNow(_clock); break;
                case HappeningKind.SecondUsed: _hero.SecondNow(_climb.Loadout.Path ?? 0, _clock); break;
                case HappeningKind.KeeperBeaten:
                    _toldWeakSpot = true;   // its own words say more
                    if (_rules.Boss(what.Blow).Beaten is LocalizedText beaten) _hud.Say(beaten.En, _clock);
                    break;
                case HappeningKind.Hushed: Note("hushed"); break;
                case HappeningKind.Disarmed: Note("disarmed"); break;
                case HappeningKind.Awed: Note("awed"); break;
                case HappeningKind.KinThawed: Note("thawed"); break;
                case HappeningKind.Frozen: Note("frozen"); break;
                case HappeningKind.Executed: Note("executed"); break;
                case HappeningKind.ScalesTipped: Note("scales"); break;
                case HappeningKind.Flooded: Note("flooded"); break;
                case HappeningKind.LightTaken when what.Value < 3: _hud.Say(_rules.Notes["light"].En + " (" + what.Value + "/3)", _clock); break;
                case HappeningKind.SoulSaved when what.Value < 3: _hud.Say(_rules.Notes["saved"].En + " (" + what.Value + "/3)", _clock); break;
                case HappeningKind.PartLost when what.Blow == "sewn": Note("torn"); break;
                case HappeningKind.OathBroken: _hud.Say("You broke its watch!", _clock); break;
                case HappeningKind.CircleCloses: _hud.Say("Time is up, the circle is closing", _clock); break;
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

        private void Note(string what) => _hud.Say(_rules.Notes[what].En, _clock);

        private static string AttackText(Happening what)
        {
            switch (what.Plan + " " + what.Blow)
            {
                case "ring goblin": return "A horde of goblins surrounds you";
                case "flank wolf": return "Wolves are forming a ring";
                case "side wolf": return "A pack of wolves";
                case "side bomber": return "Firebombers are coming";
                case "squad shield": return "Shields in front, a shaman behind";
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
            Ui.Clear(_page);
            if (!paused) return;
            _ui.Backdrop(_page, new Color(.05f, .04f, .07f, .6f));
            var box = _ui.Framed(_page, 400, 200, 480, 300, Ui.Gold, new Color32(20, 16, 25, 255)).transform;
            _ui.Title(box, 20, 16, 436, 56, 44, Ui.Paper, "Paused", TextAnchor.UpperCenter);
            _ui.Button(box, 88, 84, 300, 50, "Go on (P)", () => Pause(false), true, 19);
            _ui.Button(box, 88, 146, 300, 50, "Save and leave", SaveAndLeave, false, 19);
            _ui.Body(box, 20, 200, 436, 24, 14, Ui.Dim, "This fight will begin again from its start.", TextAnchor.UpperCenter);
            LoudnessButtons.Draw(_ui, box, 88, 230, _saves, () => { Save(); Pause(true); });
        }
    }
}
