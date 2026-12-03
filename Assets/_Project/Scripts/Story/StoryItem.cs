using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// A prop the character can handle. Day props are groups whose pivot is not at their middle,
    /// so this tracks the visual centre and moves the object by it.
    /// </summary>
    public sealed class StoryItem
    {
        private readonly Vector3 localCentre;
        private readonly Vector3 size;

        public Transform Transform { get; }

        public StoryItem(Transform transform)
        {
            Transform = transform;
            // from the meshes rather than the renderers, so it also works while the prop is switched off
            bool any = false;
            var bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var filter in transform.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var mesh = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var offset = Vector3.Scale(mesh.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    var point = filter.transform.TransformPoint(mesh.center + offset);
                    if (!any) { bounds = new Bounds(point, Vector3.zero); any = true; }
                    else bounds.Encapsulate(point);
                }
            }
            localCentre = transform.InverseTransformPoint(bounds.center);
            size = bounds.size;
        }

        public Vector3 Centre => Transform.TransformPoint(localCentre);

        /// <summary>World size when the item was first picked out.</summary>
        public Vector3 Size => size;

        public void MoveTo(Vector3 centre) => Transform.position += centre - Centre;

        public void MoveTo(Vector3 centre, Quaternion rotation)
        {
            Transform.rotation = rotation;
            MoveTo(centre);
        }
    }
}
