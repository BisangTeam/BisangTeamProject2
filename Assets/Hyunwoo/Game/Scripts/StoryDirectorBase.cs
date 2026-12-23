using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 씬마다 하나 있는 연출 감독. StoryCue 같은 공용 부품은 이것만 알면 된다.
    public abstract class StoryDirectorBase : MonoBehaviour
    {
        public static StoryDirectorBase Current { get; private set; }

        // 비상 전원이 들어와 있는가. 씬마다 뜻은 조금 다르지만 '불이 켜져 있다'는 점은 같다.
        public bool PowerOn { get; protected set; }

        protected virtual void Awake() => Current = this;

        protected virtual void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public abstract void SetCheckpoint(Transform point);
    }
}
