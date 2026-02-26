using System.Collections.Generic;
using Godot;
using Kubeo.Scripts.Common.Datamodels;

namespace Kubeo.Scripts.Common.Buckets
{
    public partial class RenderBucket : Node
    {
        internal sealed class ShapeMultiMesh
        {
            public int CurrentInstances = 0;
            public MultiMeshInstance3D MultiMesh = null!;
            public readonly Dictionary<int, Part> ShapeInstanceToPart = [];
        }

        public required MultiMeshInstance3D CubeMultiMesh, WedgeMultiMesh;
        public static RenderBucket Singleton { get; private set; } = null!;

        internal readonly Dictionary<Datamodels.PartEnums.PartShape, ShapeMultiMesh> PartsMultiMesh = [];
        public HashSet<Datamodels.PartEnums.PartShape> PartTypesPossible = [
            Datamodels.PartEnums.PartShape.Cube,
            Datamodels.PartEnums.PartShape.Wedge,
            Datamodels.PartEnums.PartShape.Sphere,
            Datamodels.PartEnums.PartShape.Cylinder
        ];

        public override void _Ready()
        {
            Singleton = this;
            foreach (Datamodels.PartEnums.PartShape partShape in PartTypesPossible)
            {
                PartsMultiMesh.Add(partShape, new()
                {
                    MultiMesh = GetNode<MultiMeshInstance3D>($"{partShape}MultiMeshInstance3D"),
                });
            }
        }

        public int BuildPart(Part part)
        {
            if (!PartsMultiMesh.TryGetValue(part.Shape, out ShapeMultiMesh? shapeMultiMesh))
            {
                throw new System.ArgumentException($"Unsupported part shape: {part.Shape}");
            }

            MultiMesh multiMesh = shapeMultiMesh.MultiMesh.Multimesh;
            int instanceIndex = shapeMultiMesh.CurrentInstances;

            multiMesh.SetInstanceTransform(instanceIndex, part.Transform);
            multiMesh.SetInstanceColor(instanceIndex, new(part.Color.R, part.Color.G, part.Color.B, part.Color.A));
            multiMesh.SetInstanceCustomData(instanceIndex, new((float)part.Material / 6.0f, 0f, 0f, 0f));

            shapeMultiMesh.ShapeInstanceToPart[instanceIndex] = part;
            shapeMultiMesh.CurrentInstances++;
            multiMesh.VisibleInstanceCount = shapeMultiMesh.CurrentInstances;

            part.RenderingBucketInstanceId = instanceIndex;

            return instanceIndex;
        }

        public void UpdateMaterialData(Part part)
        {
            if (!PartsMultiMesh.TryGetValue(part.Shape, out ShapeMultiMesh? shapeMultiMesh))
            {
                throw new System.ArgumentException($"Unsupported part shape: {part.Shape}");
            }

            int idx = part.RenderingBucketInstanceId;
            if (idx >= 0 && idx < shapeMultiMesh.CurrentInstances)
            {
                Color customData = new((float)part.Material / 6.0f, 0f, 0f, 0f);
                shapeMultiMesh.MultiMesh.Multimesh.SetInstanceCustomData(idx, customData);
            }
        }

        public void UpdateTransform(Part part, Transform3D transform3D)
        {
            if (!PartsMultiMesh.TryGetValue(part.Shape, out ShapeMultiMesh? shapeMultiMesh))
            {
                GD.Print($"Nope for: {part.Shape}");
                return;
            }

            int idx = part.RenderingBucketInstanceId;
            if (idx >= 0 && idx < shapeMultiMesh.CurrentInstances)
            {
                shapeMultiMesh.MultiMesh.Multimesh.SetInstanceTransform(idx, transform3D);
            }
        }

        public void UpdateColor(Part part, Color color)
        {
            if (!PartsMultiMesh.TryGetValue(part.Shape, out ShapeMultiMesh? shapeMultiMesh))
                return;

            int idx = part.RenderingBucketInstanceId;
            if (idx >= 0 && idx < shapeMultiMesh.CurrentInstances)
            {
                shapeMultiMesh.MultiMesh.Multimesh.SetInstanceColor(idx, color);
            }
        }

        public void RemovePart(Part part)
        {
            if (!PartsMultiMesh.TryGetValue(part.Shape, out ShapeMultiMesh? shapeMultiMesh))
                return;

            int idx = part.RenderingBucketInstanceId;
            if (idx < 0 || idx >= shapeMultiMesh.CurrentInstances)
                return;

            MultiMesh multiMesh = shapeMultiMesh.MultiMesh.Multimesh;
            int lastIdx = shapeMultiMesh.CurrentInstances - 1;

            shapeMultiMesh.ShapeInstanceToPart.Remove(idx);

            if (idx != lastIdx)
            {
                var lastTransform = multiMesh.GetInstanceTransform(lastIdx);
                var lastColor = multiMesh.GetInstanceColor(lastIdx);
                var lastCustomData = multiMesh.GetInstanceCustomData(lastIdx);

                multiMesh.SetInstanceTransform(idx, lastTransform);
                multiMesh.SetInstanceColor(idx, lastColor);
                multiMesh.SetInstanceCustomData(idx, lastCustomData);

                if (shapeMultiMesh.ShapeInstanceToPart.TryGetValue(lastIdx, out Part? movedPart))
                {
                    movedPart.RenderingBucketInstanceId = idx;
                    shapeMultiMesh.ShapeInstanceToPart[idx] = movedPart;
                }
            }

            shapeMultiMesh.ShapeInstanceToPart.Remove(lastIdx);
            multiMesh.SetInstanceTransform(lastIdx, new());
            multiMesh.SetInstanceColor(lastIdx, new());
            multiMesh.SetInstanceCustomData(lastIdx, new());

            shapeMultiMesh.CurrentInstances--;
            multiMesh.VisibleInstanceCount = shapeMultiMesh.CurrentInstances;
        }

        // Utility methods
        public int GetInstanceCount(Datamodels.PartEnums.PartShape shape)
        {
            return PartsMultiMesh.TryGetValue(shape, out ShapeMultiMesh? shapeMultiMesh)
                ? shapeMultiMesh.CurrentInstances
                : 0;
        }

        public int GetTotalInstanceCount()
        {
            int total = 0;
            foreach (var shapeMultiMesh in PartsMultiMesh.Values)
            {
                total += shapeMultiMesh.CurrentInstances;
            }
            return total;
        }

        public Part? GetPartAtIndex(Datamodels.PartEnums.PartShape shape, int index)
        {
            if (PartsMultiMesh.TryGetValue(shape, out ShapeMultiMesh? shapeMultiMesh))
            {
                return shapeMultiMesh.ShapeInstanceToPart.TryGetValue(index, out Part? part) ? part : null;
            }
            return null;
        }
    }
}