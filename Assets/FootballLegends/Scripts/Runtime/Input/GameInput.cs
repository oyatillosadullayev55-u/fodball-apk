using UnityEngine;
#if FL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FootballLegends.Input
{
    public enum GameAction { Primary, Secondary, Lob, Skill, Switch, Pause }

    /// <summary>
    /// Klaviatura, gamepad va ekrandagi (sensor) tugmalarni bitta ko'rinishga keltiradi.
    /// Yangi Input System yoqilgan bo'lsa shuni, aks holda eski Input Manager'ni ishlatadi.
    /// Harakat: x — o'ngga (+x), z — ekranda yuqoriga (+z).
    /// </summary>
    public sealed class GameInput
    {
        private readonly bool[] _down = new bool[6];
        private readonly bool[] _pressed = new bool[6];
        private readonly bool[] _released = new bool[6];
        private readonly bool[] _touch = new bool[6];
        private Vector2 _stick;
        private bool _touchSprint;

        public Vector2 Move { get; private set; }
        public bool Sprint { get; private set; }

        public bool Pressed(GameAction a) => _pressed[(int)a];
        public bool Released(GameAction a) => _released[(int)a];

        public void SetStick(Vector2 v) => _stick = Vector2.ClampMagnitude(v, 1);
        public void SetTouchSprint(bool on) => _touchSprint = on;
        public void SetTouchButton(GameAction a, bool down) => _touch[(int)a] = down;

        /// <summary>Har kadr boshida bir marta chaqiriladi.</summary>
        public void Poll()
        {
            var move = _stick;
            var sprint = _touchSprint;
            var now = new bool[6];
            for (var i = 0; i < 6; i++) now[i] = _touch[i];

#if FL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                move += new Vector2(
                    (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0),
                    (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
                sprint |= k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                now[(int)GameAction.Primary] |= k.jKey.isPressed || k.spaceKey.isPressed;
                now[(int)GameAction.Secondary] |= k.kKey.isPressed;
                now[(int)GameAction.Lob] |= k.lKey.isPressed;
                now[(int)GameAction.Skill] |= k.iKey.isPressed;
                now[(int)GameAction.Switch] |= k.qKey.isPressed;
                now[(int)GameAction.Pause] |= k.escapeKey.isPressed || k.pKey.isPressed;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                var stick = g.leftStick.ReadValue();
                if (stick.magnitude > 0.18f) move += stick;
                sprint |= g.rightTrigger.isPressed || g.rightShoulder.isPressed;
                now[(int)GameAction.Primary] |= g.buttonEast.isPressed;
                now[(int)GameAction.Secondary] |= g.buttonSouth.isPressed;
                now[(int)GameAction.Lob] |= g.buttonWest.isPressed;
                now[(int)GameAction.Skill] |= g.buttonNorth.isPressed;
                now[(int)GameAction.Switch] |= g.leftShoulder.isPressed;
                now[(int)GameAction.Pause] |= g.startButton.isPressed;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            move += new Vector2(
                (UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                (UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                (UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow) ? 1 : 0) -
                (UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            sprint |= UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
            now[(int)GameAction.Primary] |= UnityEngine.Input.GetKey(KeyCode.J) || UnityEngine.Input.GetKey(KeyCode.Space);
            now[(int)GameAction.Secondary] |= UnityEngine.Input.GetKey(KeyCode.K);
            now[(int)GameAction.Lob] |= UnityEngine.Input.GetKey(KeyCode.L);
            now[(int)GameAction.Skill] |= UnityEngine.Input.GetKey(KeyCode.I);
            now[(int)GameAction.Switch] |= UnityEngine.Input.GetKey(KeyCode.Q);
            now[(int)GameAction.Pause] |= UnityEngine.Input.GetKey(KeyCode.Escape) || UnityEngine.Input.GetKey(KeyCode.P);
#endif
            Move = Vector2.ClampMagnitude(move, 1);
            Sprint = sprint;
            for (var i = 0; i < 6; i++)
            {
                _pressed[i] = now[i] && !_down[i];
                _released[i] = !now[i] && _down[i];
                _down[i] = now[i];
            }
        }

        /// <summary>Ekran o'chganda yoki pauzada tugmalar "yopishib" qolmasin.</summary>
        public void Reset()
        {
            _stick = Vector2.zero;
            _touchSprint = false;
            for (var i = 0; i < 6; i++) _touch[i] = false;
        }
    }
}
