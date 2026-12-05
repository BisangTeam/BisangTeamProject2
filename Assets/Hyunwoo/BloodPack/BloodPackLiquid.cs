using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.BloodPack
{
    // 원래 팩 사진 뒤에 내부 실루엣을 아래부터 채운다. 팩 하나는 장기에 사용할 때 전부 소모된다.
    public sealed class BloodPackLiquid : Image
    {
        [SerializeField, Range(0f, 1f)] private float fillLevel = 0.79f;

        protected override void OnEnable()
        {
            base.OnEnable();
            sprite = Resources.Load<Sprite>("BloodPackFluid");
            type = Type.Filled;
            fillMethod = FillMethod.Vertical;
            fillOrigin = (int)OriginVertical.Bottom;
            fillAmount = fillLevel;
            raycastTarget = false;
        }
    }
}
