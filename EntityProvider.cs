using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;

namespace HuntEspPrototype;

public sealed class EntityProvider : IEntityProvider, IDisposable
{
    private readonly Process process;
    private readonly MemoryReader memory;
    private readonly OffsetProfile profile;
    private bool disposed;
    private bool useSimulationMode = false;

    public EntityProvider(Process process)
    {
        this.process = process ?? throw new ArgumentNullException(nameof(process));
        profile = OffsetProfile.Current;
        
        try
        {
            memory = new MemoryReader(process);
            Console.WriteLine($"✅ MemoryReader initialized. Base: 0x{memory.BaseAddress:X}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Нет доступа к памяти! Режим симуляции. {ex.Message}");
            useSimulationMode = true;
            memory = null!;
        }
    }

    public IReadOnlyList<GameEntity> GetEntities()
    {
        if (useSimulationMode)
            return GetSimulatedEntities();

        try
        {
            var entities = new List<GameEntity>();

            // Читаем gEnv
            IntPtr gEnvPtr = memory.BaseAddress + (int)profile.GEnvRva;
            Console.WriteLine($"📍 gEnv at: 0x{gEnvPtr:X}");
            
            if (!memory.Read(gEnvPtr, out IntPtr gEnv))
            {
                Console.WriteLine("❌ Failed to read gEnv");
                return entities;
            }
            Console.WriteLine($"📍 gEnv value: 0x{gEnv:X}");

            // Читаем EntitySystem
            IntPtr entitySystemPtr = gEnv + profile.EntitySystem;
            if (!memory.Read(entitySystemPtr, out IntPtr entitySystem))
            {
                Console.WriteLine("❌ Failed to read EntitySystem");
                return entities;
            }
            Console.WriteLine($"📍 EntitySystem: 0x{entitySystem:X}");

            // Читаем EntityList
            IntPtr entityListPtr = entitySystem + profile.EntityList;
            if (!memory.Read(entityListPtr, out IntPtr entityList))
            {
                Console.WriteLine("❌ Failed to read EntityList");
                return entities;
            }
            Console.WriteLine($"📍 EntityList: 0x{entityList:X}");

            // Читаем EntityCount
            IntPtr entityCountPtr = entitySystem + profile.EntityCount;
            if (!memory.Read(entityCountPtr, out short entityCount))
            {
                Console.WriteLine("❌ Failed to read EntityCount");
                return entities;
            }
            Console.WriteLine($"📊 EntityCount: {entityCount}");

            int count = Math.Min((int)entityCount, 200);
            for (int i = 0; i < count; i++)
            {
                IntPtr entityPtr = entityList + (i * profile.Entity.EntitySize);
                if (!memory.Read(entityPtr, out IntPtr entity))
                    continue;

                var gameEntity = ReadEntity(entity);
                if (gameEntity != null && gameEntity.IsAlive)
                    entities.Add(gameEntity);
            }

            Console.WriteLine($"✅ Found {entities.Count} entities");
            return entities;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error reading entities: {ex.Message}");
            useSimulationMode = true;
            return GetSimulatedEntities();
        }
    }

    private GameEntity? ReadEntity(IntPtr entityPtr)
    {
        var entity = new GameEntity();

        // Читаем ID
        if (!memory.Read(entityPtr + profile.Entity.Id, out int id))
            return null;
        entity.Id = id;

        // Читаем позицию
        if (!memory.Read(entityPtr + profile.Entity.Position, out Vector3 pos))
            return null;
        entity.Position = pos;

        // Читаем вращение
        if (!memory.Read(entityPtr + profile.Entity.Rotation, out Vector3 rot))
            return null;
        entity.Rotation = rot;

        // Читаем имя класса
        if (memory.Read(entityPtr + profile.Entity.ClassPointer, out IntPtr classPtr))
        {
            if (memory.Read(classPtr + profile.Entity.ClassName, out IntPtr namePtr))
            {
                entity.ClassName = ReadString(namePtr);
            }
        }

        // Определяем тип (можно добавить логику позже)
        entity.IsPlayer = entity.ClassName.Contains("Player") || entity.ClassName.Contains("Character");
        entity.IsEnemy = !entity.IsPlayer;
        entity.IsAlive = entity.Health > 0;
        entity.Name = entity.IsPlayer ? $"Hunter_{id}" : entity.ClassName;

        return entity;
    }

    private string ReadString(IntPtr ptr)
    {
        var bytes = new List<byte>();
        for (int i = 0; i < 256; i++)
        {
            if (!memory.Read(ptr + i, out byte b))
                break;
            if (b == 0)
                break;
            bytes.Add(b);
        }
        return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
    }

    public GameCamera GetCamera()
    {
        if (useSimulationMode)
            return GetDefaultCamera();

        try
        {
            IntPtr gEnvPtr = memory.BaseAddress + (int)profile.GEnvRva;
            if (!memory.Read(gEnvPtr, out IntPtr gEnv))
                return GetDefaultCamera();

            IntPtr cameraSystemPtr = gEnv + profile.Camera.System;
            if (!memory.Read(cameraSystemPtr, out IntPtr cameraSystem))
                return GetDefaultCamera();

            IntPtr cameraBasePtr = cameraSystem + profile.Camera.Base;
            if (!memory.Read(cameraBasePtr, out IntPtr cameraBase))
                return GetDefaultCamera();

            if (!memory.Read(cameraBase + profile.Camera.View, out Matrix4x4 view))
                return GetDefaultCamera();

            if (!memory.Read(cameraBase + profile.Camera.Projection, out Matrix4x4 projection))
                return GetDefaultCamera();

            if (!memory.Read(cameraBase + profile.Camera.Position, out Vector3 position))
                return GetDefaultCamera();

            Console.WriteLine($"📷 Camera at: {position}");
            return new GameCamera(position, view, projection);
        }
        catch
        {
            return GetDefaultCamera();
        }
    }

    private GameCamera GetDefaultCamera()
    {
        Vector3 position = new(0f, 1.7f, 0f);
        Matrix4x4 view = Matrix4x4.CreateLookAt(
            position,
            new Vector3(0f, 1.5f, 50f),
            Vector3.UnitY);
        Matrix4x4 projection = Matrix4x4.CreatePerspectiveFieldOfView(
            MathF.PI / 3f,
            16f / 9f,
            0.1f,
            5000f);
        return new GameCamera(position, view, projection);
    }

    private IReadOnlyList<GameEntity> GetSimulatedEntities()
    {
        var entities = new List<GameEntity>();
        var random = new Random();

        for (int i = 0; i < 10; i++)
        {
            float angle = (float)(i * Math.PI / 5 + DateTime.Now.Ticks / 10000000000.0f);
            float distance = 15 + random.Next(0, 35);
            
            var entity = new GameEntity
            {
                Id = i + 1,
                Name = $"Player_{i + 1}",
                ClassName = i % 2 == 0 ? "Hunter" : "Grunt",
                Position = new Vector3(
                    (float)Math.Cos(angle) * distance,
                    1.7f,
                    (float)Math.Sin(angle) * distance + 10
                ),
                IsPlayer = i < 2,
                IsEnemy = i >= 2,
                IsAlive = true,
                Health = random.Next(30, 100),
                Rotation = Vector3.Zero
            };
            
            entities.Add(entity);
        }

        return entities;
    }

    public void Dispose()
    {
        if (!disposed)
        {
            memory?.Dispose();
            disposed = true;
        }
    }
}