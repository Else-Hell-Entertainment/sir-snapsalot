// (c) 2026 Else Hell Entertainment
// License: MIT License (see LICENSE in project root for details)
// Author: Pekka Heljakka <pekka.heljakka@tuni.fi>

using System.Collections.Generic;
using EHE.Common.Godot;
using EHE.Common.Godot.Extensions;
using EHE.Common.Godot.Logging;
using EHE.SirSnapsalot.Config;
using EHE.SirSnapsalot.LevelObjects;
using Godot;

namespace EHE.SirSnapsalot.LevelSystem
{
    [GlobalClass]
    public partial class GridCell : Node3D
    {
        public enum Direction
        {
            North,
            South,
            East,
            West,
        }

        public int GridId;

        private int _gridScale = SystemConfig.GridScale;

        // Used to quickly reference to the child nodes under this cell in the
        // node tree. This is used for lookup when removing component instances.
        private HashSet<Node3D> _componentInstances = new HashSet<Node3D>();

        [Export]
        public Vector2I GridCoordinates;

        [Export]
        public Godot.Collections.Array<CellComponentData> Components;

        public override void _Ready()
        {
            base._Ready();
            if (Components == null)
            {
                Components = new Godot.Collections.Array<CellComponentData>();
            }
            int x = 1 + (int)GlobalPosition.X / _gridScale;
            int y = 1 + (int)GlobalPosition.Z / _gridScale;
            string xStr = x.ToString().PadRight(3, '0');
            string yStr = y.ToString().PadLeft(3, '0');
            string gridIdStr = xStr + yStr;
            GridId = int.Parse(gridIdStr);

            // TODO: Replace temp solution with a proper implementation!
            // When the level is loaded from a saved file, this ensures that
            // all the level objects are once again removable from the scene.
            foreach (var levelObject in this.GetChildren<LevelObject>())
            {
                levelObject.Place();
                _componentInstances.Add(levelObject);
            }
        }

        public void AddComponent(CellComponent.Position position, CellComponent component)
        {
            CellComponentData compData = new CellComponentData();
            compData.Position = position;
            compData.Component = component;
            Components.Add(compData);
        }

        /// <summary>
        /// Generates all the cell components that have been added to the cell.
        /// </summary>
        public void GenerateCellCellComponents()
        {
            foreach (var c in Components)
            {
                SpawnCellComponent(c.Position, c.Component);
            }
        }

        /// <summary>
        /// Spawns a component in the cell at the specified position.
        /// </summary>
        /// <param name="position"></param>
        /// <param name="component"></param>
        ///
        /// <remarks>
        /// If the object instantiated from the <paramref name="component"/>
        /// implements the <see cref="IPlaceable"/> interface, its
        /// <see cref="IPlaceable.Place()"/> is called. However, this method
        /// will <b>not</b> check the value of <see cref="IPlaceable.CanPlace"/>
        /// before placement so the placement criteria must be validated
        /// elsewhere.
        /// </remarks>
        public void SpawnCellComponent(CellComponent.Position position, CellComponent component)
        {
            var componentInstance = (Node3D)component.GetSceneInstance();

            if (!_componentInstances.Add(componentInstance))
            {
                this.LogWarning(
                    $"Trying to add {componentInstance.GetName()} to cell {GridCoordinates} again, returning."
                );
                return;
            }

            AddChild(componentInstance);

            // var sceneOwner = GetTree().CurrentScene;
            // if (sceneOwner != null)
            // {
            //     componentInstance.Owner = sceneOwner;
            // }

            componentInstance.Owner = Owner;

            // The type check is required (for now) since floors and walls are
            // not inherited from LevelObject or IPlaceable. If they were,
            // componentInstance could be casted directly to either of those
            // when the instance is fetched from the resource.
            // TODO: Make walls and floors implement IPlaceable or inherit LevelObject.
            if (componentInstance is IPlaceable placeable)
            {
                // placeable.CanPlace cannot be checked here because the
                // componentInstance is a new object and by default that
                // property is false. The placeability of the object should be
                // checked before calling this method.
                placeable.Place();
            }

            SetComponentPosition(componentInstance, position);
            SetComponentRotation(componentInstance, position);
        }

        /// <summary>
        /// Spawns a component in the cell with the given rotation at the
        /// specified position.
        /// </summary>
        ///
        /// <param name="componentResource">
        ///     The component resource that contains definition for the
        ///     instance.</param>
        /// <param name="rotation">
        ///     The rotation of the placed instance as Euler angles in radians.
        ///     I.e., the rotation of the 3D object in the 3D space.</param>
        /// <param name="componentPosition">
        ///     The position of the component in the cell (one of the edges or
        ///     in the middle). Default is <see cref="CellComponent.Position.Floor"/>
        ///     aka in the middle of the cell.</param>
        ///
        /// <remarks>
        /// <para>
        ///     Currently the <paramref name="componentPosition"/> is only used by
        ///     the WallComponents as the wall instances don't implement the
        ///     <see cref="IRotatable"/> interface and thus, require special logic.
        /// </para>
        /// <para>
        ///     If the object instantiated from the <paramref name="componentResource"/>
        ///     implements the <see cref="IPlaceable"/> interface, its
        ///     <see cref="IPlaceable.Place()"/> is called. However, this method
        ///     will <b>not</b> check the value of <see cref="IPlaceable.CanPlace"/>
        ///     before placement so the placement criteria must be validated
        ///     elsewhere.
        /// </para>
        /// </remarks>
        public void SpawnCellComponent(
            CellComponent componentResource,
            Vector3 rotation,
            CellComponent.Position componentPosition = CellComponent.Position.Floor
        )
        {
            Node3D componentInstance = (Node3D)componentResource.GetSceneInstance();

            if (!_componentInstances.Add(componentInstance))
            {
                this.LogWarning(
                    $"Trying to add {componentInstance.GetName()} to cell {GridCoordinates} again, returning."
                );
                return;
            }

            AddChild(componentInstance);
            componentInstance.Owner = Owner;
            componentInstance.Rotation = rotation;

            // The type check is required (for now) since floors and walls are
            // not inherited from LevelObject or IPlaceable. If they were,
            // componentInstance could be casted directly to either of those
            // when the instance is fetched from the resource.
            // TODO: Make walls and floors implement IPlaceable or inherit LevelObject.
            if (componentInstance is IPlaceable placeable)
            {
                // placeable.CanPlace cannot be checked here because the
                // componentInstance is a new object and by default that
                // property is false. The placeability of the object should be
                // checked before calling this method.
                placeable.Place();
            }

            if (componentResource is WallComponent)
            {
                // Special logic needed by the current implementation of
                // WallComponents. Wall object don't currently implement
                // IRotatable so their rotation and placement needs to be
                // handled differently.
                // TODO: Make walls implement IRotatable.
                SetComponentPosition(componentInstance, componentPosition);
                SetComponentRotation(componentInstance, componentPosition);
            }
        }

        public bool AddComponentInstance(LevelObject componentInstance, Vector3 rotation)
        {
            if (!_componentInstances.Add(componentInstance))
            {
                this.LogWarning(
                    $"Trying to add {componentInstance.GetName()} to cell {GridCoordinates} again, returning."
                );
                return false;
            }

            AddChild(componentInstance);
            componentInstance.Place();
            componentInstance.Rotation = rotation;
            return true;
        }

        /// <summary>
        /// Removes the given component instance node from this cell if
        /// possible. Note: This will only remove the node from the scene tree,
        /// the memory is <b>not</b> freed.
        /// </summary>
        ///
        /// <param name="componentInstance">The component instance to remove.</param>
        ///
        /// <returns>
        /// <c>true</c> if the instance was removed successfully,
        /// <c>false</c> otherwise.
        /// </returns>
        ///
        /// <remarks>
        /// If the given <paramref name="componentInstance"/> is <c>null</c> or
        /// otherwise invalid, an error is logged using
        /// <see cref="SimpleLoggingExtensions"/> and <c>false</c> is returned.
        /// </remarks>
        public bool RemoveComponentInstance(Node3D componentInstance)
        {
            if (!IsInstanceValid(componentInstance))
            {
                this.LogError($"{nameof(componentInstance)} was null or invalid, returning false");
                return false;
            }

            // TODO: Remove debug code.
            this.LogDebug("Trying to remove", componentInstance.GetHashCode());
            DebugPrintComponentInstanceHashes();

            if (!_componentInstances.Remove(componentInstance))
            {
                // Given instance is not a child of this cell.
                return false;
            }

            // TODO: Remove debug code.
            DebugPrintComponentInstanceHashes();

            // RemoveChild is used instead of QueueFree because freeing the
            // memory would prevent pooling the components in the future. Also
            // it should be easier manage pooling from somewhere else.
            // TODO: Invoke an event when the component is removed?
            RemoveChild(componentInstance);
            return true;
        }

        public void ClearCellComponents()
        {
            var children = GetChildren();
            foreach (var child in children)
            {
                child.QueueFree();
            }

            Components.Clear();
            _componentInstances.Clear();
        }

        public void SetComponentPosition(Node3D component, CellComponent.Position position)
        {
            Vector3 globalRoot = GlobalPosition;
            switch (position)
            {
                case CellComponent.Position.Floor:
                    component.GlobalPosition = globalRoot + new Vector3(0, 0, 0);
                    break;
                case CellComponent.Position.NorthWall:
                    component.GlobalPosition = globalRoot + new Vector3(0, 0, -1) * _gridScale / 2;
                    break;
                case CellComponent.Position.SouthWall:
                    component.GlobalPosition = globalRoot + new Vector3(0, 0, 1) * _gridScale / 2;
                    break;
                case CellComponent.Position.EastWall:
                    component.GlobalPosition = globalRoot + new Vector3(1, 0, 0) * _gridScale / 2;
                    break;
                case CellComponent.Position.WestWall:
                    component.GlobalPosition = globalRoot + new Vector3(-1, 0, 0) * _gridScale / 2;
                    break;
            }
        }

        public void SetComponentRotation(Node3D component, CellComponent.Position position)
        {
            switch (position)
            {
                case CellComponent.Position.Floor:
                    component.RotationDegrees = new Vector3(0, 0, 0);
                    break;
                case CellComponent.Position.NorthWall:
                    component.RotationDegrees = new Vector3(0, 0, 0);
                    break;
                case CellComponent.Position.SouthWall:
                    component.RotationDegrees = new Vector3(0, 180, 0);
                    break;
                case CellComponent.Position.EastWall:
                    component.RotationDegrees = new Vector3(0, -90, 0);
                    break;
                case CellComponent.Position.WestWall:
                    component.RotationDegrees = new Vector3(0, 90, 0);
                    break;
            }
        }

        /// <summary>
        /// Is it possible to move OUT of the cell INTO the specified direction? This method is used for pathfinding
        /// purposes. For involuntary movement, use IsSolid to check if the cell is impassable.
        /// Note that floor being impassable does not prevent exiting the cell.
        /// Use IsPassableFromDirection to check if movement INTO the cell from a direction is blocked.
        ///
        /// </summary>
        /// <param name="direction"></param>
        /// <returns></returns>
        public bool IsPassableToDirection(Direction direction)
        {
            foreach (var c in Components)
            {
                CellComponent.Position pos = c.Position;
                CellComponent cell = c.Component;
                if (cell.BlocksMovement)
                {
                    switch (direction)
                    {
                        case Direction.North:
                            if (pos == CellComponent.Position.NorthWall)
                            {
                                return false;
                            }

                            break;
                        case Direction.South:
                            if (pos == CellComponent.Position.SouthWall)
                            {
                                return false;
                            }

                            break;
                        case Direction.East:
                            if (pos == CellComponent.Position.EastWall)
                            {
                                return false;
                            }

                            break;
                        case Direction.West:
                            if (pos == CellComponent.Position.WestWall)
                            {
                                return false;
                            }

                            break;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Is it possible to move INTO the cell FROM the specified direction? If the floor is blocked, movement into the
        /// cell is blocked from any direction.
        /// Use IsPassableToDirection to check if movement out of the cell in a direction is blocked.
        /// This method is used for pathfinding purposes. For involuntary movement, use
        /// IsSolid to check if the cell is impassable.
        /// </summary>
        /// <param name="direction"></param>
        /// <returns></returns>
        public bool IsPassableFromDirection(Direction direction)
        {
            foreach (var c in Components)
            {
                CellComponent.Position pos = c.Position;
                CellComponent cell = c.Component;
                if (cell.BlocksMovement)
                {
                    if (pos == CellComponent.Position.Floor)
                    {
                        return false; // Floor blocks movement into the cell from any direction.
                    }

                    switch (direction)
                    {
                        case Direction.North:
                            if (pos == CellComponent.Position.NorthWall)
                            {
                                return false;
                            }

                            break;
                        case Direction.South:
                            if (pos == CellComponent.Position.SouthWall)
                            {
                                return false;
                            }

                            break;
                        case Direction.East:
                            if (pos == CellComponent.Position.EastWall)
                            {
                                return false;
                            }

                            break;
                        case Direction.West:
                            if (pos == CellComponent.Position.WestWall)
                            {
                                return false;
                            }

                            break;
                    }
                }
            }

            return true;
        }

        // TODO: Remove debug code.
        private void DebugPrintComponentInstanceHashes()
        {
#if DEBUG
            foreach (var componentInstance in _componentInstances)
            {
                GD.Print(componentInstance.GetType(), ":", componentInstance.GetHashCode());
            }
#endif
        }
    }
}
