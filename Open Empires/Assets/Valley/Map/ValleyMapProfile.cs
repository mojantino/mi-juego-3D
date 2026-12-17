using UnityEngine;

public enum ValleyMapProfile { Low = 0, Medium = 1, High = 2 }

// Central description of the three environment profiles. The numbers follow the
// Valley laboratory: Low drops card detail and post-processing, Medium is the
// Android default, High is used on desktop/editor and for final art review.
public sealed class ValleyMapProfileSettings
{
    public ValleyMapProfile Profile;
    public float TreeLod0;
    public float TreeLod1;
    public bool PostFx;
    public bool TreeShadows;
    public int ShadowResolution;
    public float ShadowDistance;
    public float RenderScale;
    public int ShadowCascades;
    public float GrassDensity;
    public float FlowerDensity;
    public float ShrubDensity;
    public float FernDensity;
    public float ReedDensity;
    public int MaxTalus;
    public int TreeCandidatesPerSector;
    public float BaseMeadowRadius;

    public static ValleyMapProfileSettings For(ValleyMapProfile profile)
    {
        int p = (int)profile;
        return new ValleyMapProfileSettings
        {
            Profile = profile,
            TreeLod0 = profile == ValleyMapProfile.Low ? 0.31f : 0.15f,
            TreeLod1 = 0.034f,
            PostFx = p >= 1,
            TreeShadows = p >= 2,
            ShadowResolution = 1024 << p,
            ShadowDistance = profile == ValleyMapProfile.Low ? 70f : 95f,
            RenderScale = profile == ValleyMapProfile.Low ? 0.78f : 1f,
            ShadowCascades = profile == ValleyMapProfile.Low ? 1 : 2,
            GrassDensity = profile == ValleyMapProfile.Low ? 0.45f : profile == ValleyMapProfile.Medium ? 0.80f : 1.15f,
            FlowerDensity = profile == ValleyMapProfile.Low ? 0.45f : profile == ValleyMapProfile.Medium ? 0.85f : 1.15f,
            ShrubDensity = profile == ValleyMapProfile.Low ? 0.55f : profile == ValleyMapProfile.Medium ? 0.85f : 1.15f,
            FernDensity = profile == ValleyMapProfile.Low ? 0.45f : profile == ValleyMapProfile.Medium ? 0.85f : 1.15f,
            ReedDensity = profile == ValleyMapProfile.Low ? 0.55f : profile == ValleyMapProfile.Medium ? 0.95f : 1.20f,
            MaxTalus = profile == ValleyMapProfile.Low ? 60 : profile == ValleyMapProfile.Medium ? 140 : 220,
            TreeCandidatesPerSector = profile == ValleyMapProfile.Low ? 9 : profile == ValleyMapProfile.Medium ? 14 : 20,
            BaseMeadowRadius = 24f,
        };
    }
}
