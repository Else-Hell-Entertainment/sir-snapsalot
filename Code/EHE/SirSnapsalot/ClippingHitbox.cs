// (c) 2026 Else Hell Entertainment
// License: MIT License (see LICENSE in project root for details)
// Author: Miska Rihu <miska.rihu@tuni.fi>

using EHE.Common.Godot.Logging;
using Godot;

namespace EHE.SirSnapsalot
{
    /// <summary>
    /// This class could be used in place of the <c>Area3D</c> nodes in
    /// <c>LevelObject</c>s to check for placement validity.
    /// Currently this is not used anywhere.
    /// </summary>
    public partial class ClippingHitbox : Area3D
    {
        private CollisionShape3D _collider = new CollisionShape3D();
        private BoxShape3D _colliderShape = new BoxShape3D();

        public ClippingHitbox(float gridSize, float margin = 0.1f)
        {
            Name = "ClippingHitbox";
            Monitorable = false;
            CollisionLayer = 0;

            _colliderShape.Size = new Vector3(gridSize - margin, gridSize - margin, gridSize - margin);

            _collider.Shape = _colliderShape;
            _collider.DebugColor = Color.Color8(255, 0, 0);
            _collider.Position = new Vector3(0, gridSize / 2, 0);
        }

        public override void _Ready()
        {
            CallDeferred(Node.MethodName.AddChild, _collider);
            this.LogDebug("Ready");
        }

        public void Enable()
        {
            Monitoring = true;
            this.LogDebug("Enabled");
        }

        public void Disable()
        {
            Monitoring = false;
            this.LogDebug("Disabled");
        }
    }
}
