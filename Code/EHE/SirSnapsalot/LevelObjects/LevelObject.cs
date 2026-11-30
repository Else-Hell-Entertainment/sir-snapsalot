using EHE.Common.Godot;
using EHE.Common.Godot.Logging;
using Godot;

namespace EHE.SirSnapsalot.LevelObjects
{
    public abstract partial class LevelObject : Node3D, IRotatable, IPlaceable
    {
        private const float ROTATION_ANGLE_CW = -Mathf.Pi / 2;
        private const float ROTATION_ANGLE_CCW = Mathf.Pi / 2;

        [Export]
        private CollisionShape3D _collisionShape = null;

        private Area3D _clippingHitbox = null;

        // TODO: Implement placement restrictions for LevelObjects here.
        /// <summary>
        /// <inheritdoc/>
        /// </summary>
        ///
        /// <remarks>
        /// Still WIP. Currently, this will always return <c>true</c>.
        /// </remarks>
        public bool CanPlace { get; private set; } = true;

        /// <inheritdoc/>
        public bool IsPlaced { get; private set; } = false;

        #region Godot API

        /// <summary>
        /// Checks if a <see cref="CollisionShape3D"/> is defined for this
        /// object and sets its <see cref="CollisionShape3D.Disabled"/>
        /// property to <c>true</c>.
        /// </summary>
        ///
        /// <seealso cref="Node._Ready()"/>
        public override void _Ready()
        {
            if (_collisionShape == null)
            {
                this.LogWarning($"No collision shape defined! Did you forget to set exports?");
            }
            else
            {
                _collisionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
            }

            CreateClippingHitbox();
            EnableClippingHitbox();
        }

        /// <inheritdoc />
        public override void _ExitTree()
        {
            DisableClippingHitbox();
        }

        #endregion

        #region IRotatable

        /// <inheritdoc/>
        public void Rotate(IRotatable.RotationDirection direction)
        {
            this.LogDebug($"Rotating, {direction}");
            switch (direction)
            {
                case IRotatable.RotationDirection.None:
                    // Nothing to do.
                    this.LogWarning($"Rotation direction was {IRotatable.RotationDirection.None}. Was this intentional?");
                    break;
                case IRotatable.RotationDirection.Clockwise:
                    GlobalRotate(Vector3.Up, ROTATION_ANGLE_CW);
                    break;
                case IRotatable.RotationDirection.CounterClockwise:
                    GlobalRotate(Vector3.Up, ROTATION_ANGLE_CCW);
                    break;
                default:
                    this.LogError("Invalid rotation direction!");
                    break;
            }
        }

        #endregion

        #region IPlaceable

        /// <summary>
        /// Enables the collision shape for this level object and sets
        /// <see cref="IsPlaced"/> to <c>true</c>.
        /// </summary>
        ///
        /// <remarks>
        /// If extra logic needed (for example custom animations, etc.), that
        /// can be done by overriding the <see cref="OnPlace()"/> method.
        /// </remarks>
        public void Place()
        {
            if (IsInstanceValid(_collisionShape))
            {
                _collisionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
            }

            DisableClippingHitbox();

            IsPlaced = true;
            OnPlace();
        }

        #endregion

        #region Protected API

        /// <summary>
        /// Executed after the common logic in the <see cref="Place()"/> method.
        /// </summary>
        protected virtual void OnPlace() { }

        #endregion

        #region Private API

        #region Clipping Hitbox

        /// <summary>
        /// Creates a clipping hitbox (<see cref="Area3D"/>) and adds it as a
        /// child to this level object.
        /// </summary>
        private void CreateClippingHitbox()
        {
            _clippingHitbox = new Area3D()
            {
                Name = "ClippingHitbox",
                Monitorable = false,
                CollisionLayer = 0, // Doesn't belong to any layer.
            };
            AddChild(_clippingHitbox);

            // TODO: Remove hardcoded values and replace with gridSize and margin.
            var colliderShape = new BoxShape3D() { Size = new Vector3(1.9f, 1.9f, 1.9f) };
            var collider = new CollisionShape3D()
            {
                Shape = colliderShape,
                DebugColor = Color.Color8(255, 0, 0),
                Position = new Vector3(0, 1, 0),
            };
            _clippingHitbox.AddChild(collider);
        }

        /// <summary>
        /// Enables Monitoring for _clippingHitbox and subscribes to its
        /// BodyEntered and BodyExited events.
        /// </summary>
        ///
        /// <seealso cref="OnClippingHitboxBodyEntered"/>
        /// <seealso cref="OnClippingHitboxBodyExited"/>
        private void EnableClippingHitbox()
        {
            if (!IsInstanceValid(_clippingHitbox))
            {
                this.LogError($"Cannot enable undefined clipping hitbox!");
                return;
            }

            _clippingHitbox.Monitoring = true;
            _clippingHitbox.BodyEntered += OnClippingHitboxBodyEntered;
            _clippingHitbox.BodyExited += OnClippingHitboxBodyExited;

            this.LogDebug("Clipping hitbox enabled.");
        }

        /// <summary>
        /// Disables Monitoring for _clippingHitbox and unsubscribes from its
        /// BodyEntered and BodyExited events.
        /// </summary>
        ///
        /// <seealso cref="OnClippingHitboxBodyEntered"/>
        /// <seealso cref="OnClippingHitboxBodyExited"/>
        private void DisableClippingHitbox()
        {
            if (!IsInstanceValid(_clippingHitbox))
            {
                this.LogError($"Cannot disable undefined clipping hitbox!");
                return;
            }

            _clippingHitbox.Monitoring = false;
            _clippingHitbox.BodyEntered -= OnClippingHitboxBodyEntered;
            _clippingHitbox.BodyExited -= OnClippingHitboxBodyExited;

            this.LogDebug("Clipping hitbox disabled.");
        }

        /// <summary>
        /// </summary>
        ///
        /// <param name="body">The body that entered the clipping area.</param>
        ///
        /// <remarks>
        /// This method is called when <see cref="_clippingHitbox"/> invokes
        /// its <see cref="Area3D.BodyEntered"/> event.
        /// </remarks>
        private void OnClippingHitboxBodyEntered(Node3D body)
        {
            this.LogDebug($"{body.GetName()} is LevelObject? {body is LevelObject}");
            // To change what objects this should not collide with,
            // change the collision mask of this object.
            if (body is LevelObject)
            {
                CanPlace = false;
                this.LogDebug($"Can place? {CanPlace}");
            }
        }

        /// <summary>
        /// </summary>
        ///
        /// <param name="body">The body that exited the clipping area.</param>
        ///
        /// <remarks>
        /// This method is called when <see cref="_clippingHitbox"/> invokes
        /// its <see cref="Area3D.BodyExited"/> event.
        /// </remarks>
        private void OnClippingHitboxBodyExited(Node3D body)
        {
            // Check if there are any overlapping bodies that are of type to
            // prevent placement.
            foreach (var overlappingBody in _clippingHitbox.GetOverlappingBodies())
            {
                // To change what objects this should not collide with,
                // change the collision mask of this object.
                this.LogDebug($"{body.GetName()} is LevelObject? {overlappingBody is LevelObject}");
                if (overlappingBody is LevelObject)
                {
                    return;
                }
            }

            // No overlapping bodies or they don't prevent placement.
            CanPlace = true;
            this.LogDebug($"Can place? {CanPlace}");
        }

        #endregion

        #endregion
    }
}
