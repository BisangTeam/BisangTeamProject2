using System;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Jun.Enemies
{
    public sealed class EnemyVisual : MonoBehaviour
    {
        private int Walking = Animator.StringToHash("Walking");
        private Animator animator;

        private void Awake()
        {
            animator = GetComponent<Animator>();
        }
        public void SetWalking(bool walking)
        {
            animator.SetBool(Walking, walking);
        }

        // 선택 사항. pace만큼 걷는 그림을 빠르게 넘긴다 (쫓을 때 뛰는 것처럼 보이게).
        public void SetWalking(bool walking, float pace)
        {
            animator.SetBool(Walking, walking);
            animator.speed = walking ? pace : 1f;
        }
    }
}
