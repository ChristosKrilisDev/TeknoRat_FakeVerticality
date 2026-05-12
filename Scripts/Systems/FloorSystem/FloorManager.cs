// FloorManager
//
// Singleton that owns which floor the player is currently on. Floors are
// authored as separate roots in the scene, each with its own Floor component,
// its own colliders, and its own visuals.
//
// ChangeFloor is the heart of the system. Pick a target index, and:
//   - the previous floor's colliders go off, the new one's go on
//   - floors with index <= target stay visible (these become the ghost stack
//     under the player), floors above go SetActive(false)
//   - player sprite renderers move to the floor's sortingLayer
//   - FloorParallax.CurrentFloorIndex (static) is updated so every parallax
//     script in the scene reads from one source
//   - OnFloorChanged fires for audio, lighting, quest gates, save markers
//
// We never animate continuous vertical movement. Portals act as cuts, the
// FloorParallax math handles the perceived depth and scale.

using System;
using UnityEngine;

namespace Systems.FloorSystem
{

    [DisallowMultipleComponent]
    public class FloorManager : MonoBehaviour
    {
        public static event Action<Floor> OnFloorChanged;

        [Header("Setup")]
        [SerializeField] private Floor[] floors;
        [SerializeField] private YSort playerYSort;
        [Tooltip("Player SpriteRenderers whose sorting layer is updated when changing floor.")]
        [SerializeField] private SpriteRenderer[] playerSpriteRenderers;

        [Header("Starting Floor")]
        [SerializeField] private int startingFloorIndex = 1;

        private Floor _currentFloor;

        public static FloorManager Instance { get; private set; }

        public Floor CurrentFloor => _currentFloor;

        public Floor[] Floors => floors;

        
        public void ChangeFloor(int targetIndex)
        {
            var targetFloor = GetFloor(targetIndex);

            if (targetFloor == null || targetFloor == _currentFloor) return;

            if (_currentFloor != null)
            {
                _currentFloor.SetCollidersEnabled(false);
            }
            


            _currentFloor = targetFloor;
            _currentFloor.SetCollidersEnabled(true);

            foreach (var floor in floors)
            {
                if (floor == null) continue;

                if (floor.FloorIndex <= targetIndex)
                {
                    floor.gameObject.SetActive(true);
                    if (floor != _currentFloor)
                        floor.SetCollidersEnabled(false);
                }
                else
                {
                    floor.gameObject.SetActive(false);
                }
            }

            if (playerYSort != null)
            {
                playerYSort.FloorOffset = targetFloor.ComputedFloorOffset;
                playerYSort.Sort();
            }

            ApplyPlayerSortingLayer(targetFloor.PlayerSortingLayer);

            FloorParallax.CurrentFloorIndex = targetFloor.FloorIndex;

            OnFloorChanged?.Invoke(targetFloor);
        }
        
        private void ApplyPlayerSortingLayer(string layerName)
        {
            if (playerSpriteRenderers == null || string.IsNullOrEmpty(layerName)) return;
            for (int i = 0; i < playerSpriteRenderers.Length; i++)
            {
                if (playerSpriteRenderers[i] == null) continue;
                playerSpriteRenderers[i].sortingLayerName = layerName;
            }
        }

        public Floor GetFloor(int floorIndex)
        {
            if (floors == null) return null;

            for (int i = 0; i < floors.Length; i++)
            {
                if (floors[i] != null && floors[i].FloorIndex == floorIndex)
                    return floors[i];
            }

            return null;
        }


        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        
            Instance = this;
        }

        private void Start()
        {
            foreach (var floor in floors)
            {
                floor.SetCollidersEnabled(false);
                floor.gameObject.SetActive(false);
            }

            ChangeFloor(startingFloorIndex);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
