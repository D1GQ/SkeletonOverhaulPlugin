namespace SkeletonOverhaul.Enums;

[Flags]
internal enum DisguiseStateFlags
{
    None = 0,
    Skeleton = 1 << 0,
    Disguise = 1 << 1,
    SpawnDisguise = 1 << 2,
    All = Skeleton | Disguise | SpawnDisguise
}