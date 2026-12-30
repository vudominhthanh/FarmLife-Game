using UnityEngine;

namespace FarmLife.Farming
{
	public class BarnDoorAutoOpen : MonoBehaviour
	{
		[SerializeField] private float openDistance = 1.8f;

		private Animator[] doors;
		private BoxCollider2D[] blockers;
		private Transform player;

		private void Awake()
		{
			doors = GetComponentsInChildren<Animator>();
			blockers = new BoxCollider2D[doors.Length];

			for (int i = 0; i < doors.Length; i++)
				blockers[i] = doors[i].GetComponent<BoxCollider2D>();
		}

		private void Update()
		{
			if (player == null)
			{
				var playerObject = GameObject.FindGameObjectWithTag("Player");
				if (playerObject == null) return;
				player = playerObject.transform;
			}

			for (int i = 0; i < doors.Length; i++)
			{
				bool near = Vector2.Distance(player.position, doors[i].transform.position) <= openDistance;

				if (doors[i].GetBool("isopen") != near)
					doors[i].SetBool("isopen", near);

				if (blockers[i] != null && blockers[i].enabled == near)
					blockers[i].enabled = !near;
			}
		}
	}
}