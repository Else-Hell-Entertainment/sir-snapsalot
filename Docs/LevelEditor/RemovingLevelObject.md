# Removing a Level Object

```mermaid
sequenceDiagram
    actor User
    participant Editor as LevelEditor
    participant Viewport
    participant Level
    participant Camera as Active Camera
    participant Ray as RayCast3D
    participant Physics as Physics Space
    participant Grid as LevelGrid
    participant Cell as GridCell
    participant Object as LevelObject

    User->>Editor: Press LevelEditorRemoveObject
    Editor->>Editor: _UnhandledInput(inputEvent)
    Editor->>Viewport: GetMousePosition()
    Viewport-->>Editor: mousePosition
    Editor->>Level: GetObjectUnderMouse<LevelObject>(mousePosition)
    Level->>Viewport: GetCamera3D()
    Viewport-->>Level: active camera
    Level->>Ray: Create ray and add to scene
    Level->>Camera: Project mouse position into ray
    Level->>Ray: Configure ray for camera projection
    Level->>Ray: ForceRaycastUpdate()
    Ray->>Physics: Check for collider along ray
    Physics-->>Ray: Collider or none
    Ray-->>Level: GetCollider()
    Level->>Ray: QueueFree()
    Level-->>Editor: Collider cast to LevelObject, or null

    alt No LevelObject under mouse
        Editor-->>User: Return without removing anything
    else LevelObject found
        Editor->>Object: Read GlobalPosition
        Editor->>Grid: GetGridCell(GlobalPosition)
        Grid->>Grid: Convert world position to local grid coordinates
        Grid-->>Editor: GridCell or null

        alt No GridCell at object position
            Editor-->>User: Return without removing anything
        else GridCell found
            Editor->>Cell: RemoveComponentInstance(Object)
            Cell->>Cell: Remove object from component-instance set
            alt Object was not registered in this cell
                Cell-->>Editor: false
                Editor-->>User: Removal failed and object is not queued for freeing
            else Object was registered in this cell
                Cell->>Cell: RemoveChild(Object)
                Cell-->>Editor: true
                Editor->>Object: QueueFree()
                Editor-->>User: Removal succeeded
            end
        end
    end
```

`RemoveComponentInstance` detaches the instance from the cell but does not free it. The editor queues it for freeing only after that removal succeeds.
