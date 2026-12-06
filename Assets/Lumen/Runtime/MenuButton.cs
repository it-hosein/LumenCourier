using UnityEngine;
using UnityEngine.UI;

namespace Lumen
{
    public sealed class MenuButton : Button
    {
        private GameObject focusOutline;
        private Image[] edges;

        public void SetOutline(GameObject outline)
        {
            focusOutline = outline;
            edges = outline.GetComponentsInChildren<Image>(true);
            DoStateTransition(currentSelectionState, true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (focusOutline == null)
                return;
            var highlighted = state == SelectionState.Highlighted || state == SelectionState.Pressed;
            focusOutline.SetActive(state == SelectionState.Selected || highlighted);
            if (focusOutline.activeSelf)
                focusOutline.transform.SetAsLastSibling();
            var color = highlighted ? CourierUi.Mint : CourierUi.Gold;
            foreach (var edge in edges)
                edge.color = color;
        }
    }
}
