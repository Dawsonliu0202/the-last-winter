using System.Collections.Generic;
using UnityEngine;

namespace ConcreteWinter.Presentation.Rendering
{
    /// <summary>
    /// Isolates floor renderers and colliders per FloorIndex (0, 1, 2...) inside multi-story ruins
    /// and fades upper roofs via RoofDitherController.
    /// </summary>
    public sealed class FloorVisibilityManager : MonoBehaviour
    {
        private readonly Dictionary<int, List<GameObject>> _floorGroups = new Dictionary<int, List<GameObject>>();
        private readonly List<RoofDitherController> _roofs = new List<RoofDitherController>();

        public void RegisterFloorObject(int floorIndex, GameObject obj)
        {
            if (obj == null) return;
            if (!_floorGroups.TryGetValue(floorIndex, out var list))
            {
                list = new List<GameObject>();
                _floorGroups[floorIndex] = list;
            }
            list.Add(obj);
        }

        public void RegisterRoofDither(RoofDitherController controller)
        {
            if (controller != null && !_roofs.Contains(controller))
            {
                _roofs.Add(controller);
            }
        }

        public void SetActiveFloor(int activeFloor, bool fadeRoofs)
        {
            foreach (var kv in _floorGroups)
            {
                bool show = kv.Key <= activeFloor;
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    if (kv.Value[i] != null) kv.Value[i].SetActive(show);
                }
            }

            for (int i = 0; i < _roofs.Count; i++)
            {
                if (_roofs[i] != null) _roofs[i].SetFaded(fadeRoofs);
            }
        }
    }
}
