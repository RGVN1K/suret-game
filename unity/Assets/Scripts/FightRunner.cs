using Suret.Core;
using Suret.Data;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>
    /// The bridge between Unity and the rules. It feeds the rules at a steady sixty steps a second,
    /// whatever the screen does, and shows what they answer. No rule of the game lives here.
    /// </summary>
    public sealed class FightRunner : MonoBehaviour
    {
        // After a long hitch the game slows down for a moment instead of trying to catch up and freezing again.
        private const int MostStepsInAFrame = 5;

        [SerializeField, Tooltip("Same number, same round. 0 picks a new one every time.")]
        private int _seed;

        private Rules _rules;
        private Fight _fight;
        private PlayerInput _input;
        private CameraRig _camera;
        private Transform _world;
        private ArenaView _arena;
        private HeroView _hero;
        private FoesView _foes;
        private EffectsView _effects;
        private Hud _hud;
        private float _behind;
        private float _clock;
        private bool _paused;
        private bool _started;
        private bool _botPlays;
        private float _overFor;

        private void Start()
        {
            _rules = RulesJson.Read(Resources.Load<TextAsset>("suret-rules").text);
            _input = new PlayerInput();
            _camera = new CameraRig(Camera.main);
            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.Show();
            Begin();
            _hud.ShowPanel("Hold the village", "WASD walk     Mouse aim     Space step     Q or right click charge\nThe knight swings by himself. Press Enter");
        }

        /// <summary>Starts without waiting for a key and plays round after round. Used from the Suret menu of the editor.</summary>
        public void LetTheBotPlay() => _botPlays = true;

        private void Begin()
        {
            _fight = new Fight(_rules, new Loadout(_rules, "knight"), _seed != 0 ? _seed : Random.Range(1, int.MaxValue));
            _behind = 0;
            _paused = false;
            _input.Forget();

            if (_world != null) Destroy(_world.gameObject);
            _world = new GameObject("World").transform;
            _arena = View<ArenaView>("Arena");
            _hero = View<HeroView>("Hero");
            _foes = View<FoesView>("Foes");
            _effects = View<EffectsView>("Effects");
            _arena.Show(_fight);
            _hero.Show(_fight.Hero);
            _foes.Show();
            _effects.Show();
            _hud.Begin(_fight);
        }

        private T View<T>(string name) where T : Component
        {
            var view = new GameObject(name).AddComponent<T>();
            view.transform.SetParent(_world, false);
            return view;
        }

        public bool BotPlays => _botPlays;

        private void Update() => Advance(Time.deltaTime);

        /// <summary>Moves the game on by this many seconds. Unity calls it every frame; the picture tool calls it when no frame comes.</summary>
        public void Advance(float seconds)
        {
            _input.Read();
            var over = _fight.Phase != FightPhase.Fighting;
            if (over) _overFor += seconds;
            var goesOn = _input.AgainPressed || _botPlays && (!_started || _overFor > 3);
            if (goesOn && (over || !_started))
            {
                if (over) Begin();
                _overFor = 0;
                _started = true;
                _hud.HidePanel();
                _input.Forget();
            }
            else if (_input.PausePressed && _started && !over) Pause(!_paused);

            var runs = _started && !_paused;
            if (runs)
            {
                _clock += seconds;
                RunTheRules(seconds);
            }
            _arena.Draw(_fight.Hero, _clock);
            _hero.Draw(_fight.Hero, Between, _clock);
            _foes.Draw(_fight, Between, _clock);
            _effects.Draw(_fight, _clock);
            _hud.Draw(_fight, _clock);
            _camera.Update(runs ? _effects.Shake : 0);
        }

        /// <summary>How far the picture is between the last two steps, 0 to 1.</summary>
        private float Between => _fight.Phase == FightPhase.Fighting ? Mathf.Clamp01(_behind / (float)Fight.StepTime) : 1;

        private void RunTheRules(float seconds)
        {
            if (_fight.Phase != FightPhase.Fighting) return;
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
            if (_fight.Phase == FightPhase.Won) _hud.ShowPanel("The village still stands", Tally() + "\nPress Enter to play again");
            else if (_fight.Phase == FightPhase.Lost) _hud.ShowPanel("The knight has fallen", Tally() + "\nPress Enter to try again");
        }

        private void Tell(Happening what)
        {
            _effects.Tell(what, _fight, _clock);
            switch (what.Kind)
            {
                case HappeningKind.FoeHit: _foes.Flash(what.Foe, _clock); break;
                case HappeningKind.FoeDied: _foes.Fall(what.Foe, _clock); break;
                case HappeningKind.Surrounded: _hud.Say("A horde of goblins surrounds you", _clock); break;
                case HappeningKind.ChestAppeared: _hud.Say("A chest has appeared", _clock); break;
                case HappeningKind.ChestGold: _hud.Say("There was gold in the chest", _clock); break;
                case HappeningKind.ChestHealing: _hud.Say("There was healing in the chest", _clock); break;
                case HappeningKind.ChestLightning: _hud.Say("There was lightning in the chest", _clock); break;
            }
        }

        private void Pause(bool paused)
        {
            _paused = paused;
            if (paused) _hud.ShowPanel("Paused", "Press P to go on");
            else _hud.HidePanel();
        }

        private string Tally() => _fight.Kills + " goblins    " + Mathf.FloorToInt((float)_fight.Gold) + " gold";
    }
}
