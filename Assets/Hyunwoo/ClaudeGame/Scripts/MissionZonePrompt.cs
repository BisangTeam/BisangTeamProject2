using Hyunwoo._Scripts.Write;
using Hyunwoo.Mission;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // MissionTrigger2D 구역 안에서 해당 임무가 진행 중일 때 F 안내를 띄운다.
    [RequireComponent(typeof(MissionTrigger2D), typeof(BoxCollider2D))]
    public sealed class MissionZonePrompt : MonoBehaviour
    {
        [SerializeField] private MissionDataSO mission;
        [SerializeField] private Rigidbody2D player;
        [SerializeField] private HudOverlay hud;
        [SerializeField] private string prompt = "작동";

        private BoxCollider2D _area;
        private MissionTrigger2D _trigger;

        private void Awake()
        {
            _area = GetComponent<BoxCollider2D>();
            _trigger = GetComponent<MissionTrigger2D>();
        }

        private void Update()
        {
            MissionManager missions = _trigger.Missions;
            if (missions == null || hud == null || player == null || RaycastPaperView.IsReading) return;
            if (missions.GetcurrentMission() != mission || !player.IsTouching(_area)) return;
            hud.OfferPrompt("F  " + prompt);
        }
    }
}
