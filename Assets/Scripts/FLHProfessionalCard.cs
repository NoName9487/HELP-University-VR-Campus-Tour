using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Smoothly brightens the edge and action of the highlighted card in the polished look.
    public sealed class FLHProfessionalCard : MonoBehaviour
    {
        static readonly Color QuietEdge = new Color(.6f, .8f, 1, .09f), BrightEdge = new Color(.2f, .72f, 1, 1);
        CampusCardFocus focus;
        Image ring, pill;
        Text arrow;
        Color pillQuiet, pillBright, arrowQuiet, arrowBright;
        float amount;

        public void Initialize(CampusCardFocus target, Image edge, Image action, Text pointer, Color quiet, Color bright, Color pointerQuiet, Color pointerBright)
        {
            focus = target; ring = edge; pill = action; arrow = pointer;
            pillQuiet = quiet; pillBright = bright; arrowQuiet = pointerQuiet; arrowBright = pointerBright;
            Apply();
        }
        void LateUpdate()
        {
            amount = Mathf.MoveTowards(amount, focus != null && focus.Highlighted ? 1 : 0, Time.unscaledDeltaTime * 7);
            Apply();
        }
        void Apply()
        {
            float blend = Mathf.SmoothStep(0, 1, amount);
            if (ring != null) ring.color = Color.Lerp(QuietEdge, BrightEdge, blend);
            if (pill != null) pill.color = Color.Lerp(pillQuiet, pillBright, blend);
            if (arrow != null) arrow.color = Color.Lerp(arrowQuiet, arrowBright, blend);
        }
    }
}
