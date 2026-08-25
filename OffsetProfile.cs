using System;
using System.Collections.Generic;

namespace HuntEspPrototype;

public sealed class SignatureDefinition
{
    public string Pattern { get; }
    public int Offset { get; }
    public int Length { get; }

    public SignatureDefinition(string pattern, int offset = -1, int length = 0)
    {
        Pattern = pattern;
        Offset = offset;
        Length = length;
    }
}

public sealed class EntityOffsets
{
    public int Id { get; init; } = 0x128;        // entityId
    public int Position { get; init; } = 0x134;  // position
    public int Rotation { get; init; } = 0x140;  // rotation
    public int ClassPointer { get; init; } = 0x18; // classPtr
    public int ClassName { get; init; } = 0x10;   // className
    public int RenderProxy { get; init; } = 0xA0; // renderProxy
    public int SlotsBegin { get; init; } = 0xA8;  // slotsBegin
    public int SlotsEnd { get; init; } = 0xB0;    // slotsEnd
    public int SlotCharacterInstance { get; init; } = 0x88; // slotCharInst
    public int CharacterPoseData { get; init; } = 0xC80; // charInstPoseData
    public int PoseBufferRaw { get; init; } = 0x20; // poseBufRaw
    public int PoseAbsoluteOffset { get; init; } = 0x08; // poseAbsOffset
    public int PoseJointCount { get; init; } = 0x60; // poseJointCount
    public int EntitySize { get; init; } = 0x1C0;  // entitySize
}

public sealed class CameraOffsets
{
    public int System { get; init; } = 0x90;       // camSysDefault
    public int Base { get; init; } = 0x828;        // camBaseDefault
    public int View { get; init; } = 0x230;        // camViewDefault
    public int Projection { get; init; } = 0x270;  // camProjDefault
    public int Position { get; init; } = 0x2F0;    // camPosDefault
}

public sealed class OffsetProfile
{
    public string Name { get; init; } = "Hunt: Showdown 1896 (22.08.2026)";

    // gEnv RVA (актуальный)
    public ulong GEnvRva { get; init; } = 0x31E8390;

    // gEnv struct fields
    public int PhysicsWorld { get; init; } = 0x50;
    public int EntitySystem { get; init; } = 0xC0;
    public int FrameCounter { get; init; } = 0x10C;

    // Entity list
    public int EntityList { get; init; } = 0x40098;   // entList
    public int EntityCount { get; init; } = 0x40092;  // entCount

    // Entity offsets
    public EntityOffsets Entity { get; init; } = new();
    
    // Camera offsets
    public CameraOffsets Camera { get; init; } = new();

    // Сигнатуры для поиска (актуальные)
    public Dictionary<string, SignatureDefinition> Signatures { get; init; } = new()
    {
        ["gEnv"] = new SignatureDefinition(
            "40 56 48 83 EC 30 48 89 7C 24 48 48 8B F1 48 8B 3D ?? ?? ?? ?? 48 8B 07",
            14, 7),

        ["gEnv_alt"] = new SignatureDefinition(
            "C5 FA 10 0D ?? ?? ?? ?? C5 FA 11 8D A0 00 00 00 48 8B 0D ?? ?? ?? ?? 48 8B 01",
            16, 7),

        ["entitySystem"] = new SignatureDefinition(
            "48 83 EC 28 8B 51 ?? 48 8B 0D ?? ?? ?? ?? 48 8B 01 4C 8B 40",
            8, 7),

        ["position"] = new SignatureDefinition(
            "48 8D 81 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC 8B 41 ?? C3",
            3),

        ["classInfo"] = new SignatureDefinition(
            "48 8B 41 ?? 48 8B 40 ?? C3 CC CC CC CC CC CC CC 48 69 C2 18 FF FF FF",
            3, 7),

        ["slotsBegin"] = new SignatureDefinition(
            "48 8B 81 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC 8B 41 ?? 89 02 8B 41 ?? 41 89 00",
            3),

        ["slotCharInst"] = new SignatureDefinition(
            "48 8B 81 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC 48 8B 81 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC 48 8B 81 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC 48 8D 81",
            3),

        ["charInstPoseData"] = new SignatureDefinition(
            "48 8D 81 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC 48 8B 41 ?? 48 63 D2 48 8B 04 D0 C3 CC CC CC CC 8B C2",
            3),

        ["renderProxy"] = new SignatureDefinition(
            "48 8B 81 ?? ?? ?? ?? C3 CC CC CC CC CC CC CC CC 48 8B 41 ?? 8B 88",
            3)
    };

    public static OffsetProfile Current => new();
}