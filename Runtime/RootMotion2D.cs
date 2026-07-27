using System;
using UnityEngine;

namespace DemonDragon
{
	/// <summary>
	/// Přenáší root motion z Animatoru na Rigidbody2D — pozicí (MovePosition) nebo rychlostí,
	/// podle <see cref="Mode"/> přepínaného per-state (útok, dodge, corner climb).
	/// Funguje i s Playables grafem (Animo): OnAnimatorMove volá Animator bez ohledu na to,
	/// kdo do něj hraje.
	/// </summary>
	[RequireComponent(typeof(Rigidbody2D))]
	[RequireComponent(typeof(Animator))]
	public class RootMotion2D : MonoBehaviour
	{
		public enum ApplyMode { Disabled, PositionXY, VelocityX, VelocityXY }

		Rigidbody2D rb;
		Animator animator;
		ApplyMode mode;
		Action applyStrategy;
		Vector2 animatorVelocity, deltaPosition;

		public Vector2 AnimatorVelocity => animatorVelocity;

		public ApplyMode Mode
		{
			get => mode;
			set
			{
				if (mode == value) return;
				mode = value;
				deltaPosition = Vector2.zero;
				animatorVelocity = Vector2.zero;
				applyStrategy = mode switch
				{
					ApplyMode.PositionXY => RootMotionXY,
					ApplyMode.VelocityX => VelocityX,
					ApplyMode.VelocityXY => VelocityXY,
					_ => null   // anything else = Disabled
				};
			}
		}

		void Awake()
		{
			rb = GetComponent<Rigidbody2D>();
			animator = GetComponent<Animator>();
		}

		void RootMotionXY() => rb.MovePosition(rb.position + deltaPosition);
		void VelocityX() => rb.linearVelocityX = animatorVelocity.x / Time.timeScale;
		void VelocityXY() => rb.linearVelocity = animatorVelocity / Time.timeScale;

		void FixedUpdate()
		{
			applyStrategy?.Invoke();
			deltaPosition = Vector2.zero;
		}

		void OnAnimatorMove()
		{
			animatorVelocity = animator.velocity;
			deltaPosition += (Vector2)animator.deltaPosition;
		}
	}
}
