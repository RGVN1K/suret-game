using System;
using Suret.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Suret.Game
{
    /// <summary>
    /// Keyboard and mouse. Presses are collected every frame but the rules run sixty times a second,
    /// so a press waits here until the next step takes it. Without this, a quick tap between two steps would be lost.
    /// </summary>
    public sealed class PlayerInput
    {
        private bool _skill;
        private bool _second;
        private bool _dash;

        public bool PausePressed { get; private set; }
        public bool AgainPressed { get; private set; }

        public void Read()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys == null) return;
            _dash |= keys.spaceKey.wasPressedThisFrame;
            _skill |= keys.qKey.wasPressedThisFrame || mouse != null && mouse.leftButton.wasPressedThisFrame;
            _second |= keys.eKey.wasPressedThisFrame || mouse != null && mouse.rightButton.wasPressedThisFrame;
            PausePressed = keys.pKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame;
            AgainPressed = keys.enterKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame;
        }

        public void Forget() => _skill = _second = _dash = false;

        public FightInput Take(HeroBody hero, CameraRig camera)
        {
            var input = new FightInput { Skill = _skill, Second = _second, Dash = _dash };
            Forget();
            var keys = Keyboard.current;
            if (keys != null)
            {
                input.X = Pressed(keys.dKey, keys.rightArrowKey) - Pressed(keys.aKey, keys.leftArrowKey);
                input.Y = Pressed(keys.sKey, keys.downArrowKey) - Pressed(keys.wKey, keys.upArrowKey);
                input.Hold = keys.qKey.isPressed;
            }
            input.Hold |= Mouse.current != null && Mouse.current.leftButton.isPressed;
            input.Aim = AimOf(hero, camera);
            if (input.Aim != null)
            {
                var point = camera.WorldUnder(Mouse.current.position.ReadValue());
                input.AimAt = Geometry.Distance(Stage.ToRulesX(point.x), Stage.ToRulesY(point.y), hero.X, hero.Y);
            }
            return input;
        }

        /// <summary>Where the mouse is, seen from the hero.</summary>
        public static double? AimOf(HeroBody hero, CameraRig camera)
        {
            if (Mouse.current == null) return null;
            var point = camera.WorldUnder(Mouse.current.position.ReadValue());
            return Math.Atan2(Stage.ToRulesY(point.y) - hero.Y, Stage.ToRulesX(point.x) - hero.X);
        }

        private static int Pressed(UnityEngine.InputSystem.Controls.KeyControl one, UnityEngine.InputSystem.Controls.KeyControl other) =>
            one.isPressed || other.isPressed ? 1 : 0;
    }
}
