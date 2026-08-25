using System;
using System.Collections.Generic;
using System.Numerics;

namespace HuntEspPrototype;

public sealed class GameEntity
{
    public int Id { get; set; } // Изменено с init на set
    public string Name { get; set; } = "Unknown"; // Изменено с init на set
    public string ClassName { get; set; } = "Unknown"; // Изменено с init на set
    public Vector3 Position { get; set; }
    public Vector3 Rotation { get; set; }
    public bool IsPlayer { get; set; } // Изменено с init на set
    public bool IsAlive { get; set; }
    public bool IsEnemy { get; set; } // Изменено с init на set
    public float Health { get; set; } = 100;
    public List<Vector3> Bones { get; } = new();
}

public readonly struct GameCamera
{
    public Vector3 Position { get; }
    public Matrix4x4 View { get; }
    public Matrix4x4 Projection { get; }

    public GameCamera(
        Vector3 position,
        Matrix4x4 view,
        Matrix4x4 projection)
    {
        Position = position;
        View = view;
        Projection = projection;
    }

    public Matrix4x4 ViewProjection =>
        View * Projection;
}

public interface IEntityProvider
{
    IReadOnlyList<GameEntity> GetEntities();
    GameCamera GetCamera();
}