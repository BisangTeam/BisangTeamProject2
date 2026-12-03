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
    }
}
