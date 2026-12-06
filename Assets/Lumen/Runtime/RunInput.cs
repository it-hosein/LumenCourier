using System;
using UnityEngine.InputSystem;

namespace Lumen
{
    public sealed class RunInput : IDisposable
    {
        private readonly InputActionMap map;
        public readonly InputAction Jump;
        public readonly InputAction Dash;
        public readonly InputAction Pause;
        public readonly InputAction Crouch;
        public readonly InputAction Fire;

        public RunInput()
        {
            var asset = UnityEngine.Resources.Load<InputActionAsset>("Lumen/CourierControls");
            map = asset.FindActionMap("Runner", true).Clone();
            Jump = map.FindAction("Jump", true);
            Dash = map.FindAction("Dash", true);
            Pause = map.FindAction("Pause", true);
            Crouch = map.FindAction("Crouch", true);
            Fire = map.FindAction("Fire", true);
            map.Enable();
        }

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}
