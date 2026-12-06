using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lumen
{
    public sealed class MenuFocus : MonoBehaviour
    {
        private RectTransform scope;

        public void Use(RectTransform panel, Button initial)
        {
            scope = panel;
            EventSystem.current.SetSelectedGameObject(initial == null ? null : initial.gameObject);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (scope == null || !scope.gameObject.activeInHierarchy || keyboard == null ||
                !keyboard.tabKey.wasPressedThisFrame)
                return;
            var buttons = scope.GetComponentsInChildren<Button>();
            if (buttons.Length == 0)
                return;
            var selected = EventSystem.current.currentSelectedGameObject;
            var index = System.Array.FindIndex(buttons, button => button.gameObject == selected);
            var step = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed ? -1 : 1;
            if (index < 0 && step < 0)
                index = 0;
            for (var i = 0; i < buttons.Length; i++)
            {
                index = (index + step + buttons.Length) % buttons.Length;
                if (!buttons[index].IsInteractable())
                    continue;
                EventSystem.current.SetSelectedGameObject(buttons[index].gameObject);
                return;
            }
        }
    }
}
