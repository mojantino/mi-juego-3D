using UnityEngine;

// Development pilot only. Never infer GPU time from the presentation interval.
public partial class ValleyPilot
{
#if DEVELOPMENT_BUILD && UNITY_ANDROID && !UNITY_EDITOR
    readonly FrameTiming[] timing=new FrameTiming[1];
    double cpuSum,gpuSum,mainSum;
    int cpuCount,gpuCount;
    ulong previousFrame;
    void LateUpdate()
    {
        if(!QuarryEnabled || Time.timeSinceLevelLoad<3) return;
        FrameTimingManager.CaptureFrameTimings();
        if(FrameTimingManager.GetLatestTimings(1,timing)>0)
        {
            var f=timing[0];
            if(f.frameStartTimestamp!=previousFrame || f.frameStartTimestamp==0)
            {
                previousFrame=f.frameStartTimestamp;
                if(f.cpuFrameTime>0 && f.cpuFrameTime<500)
                {
                    cpuSum+=f.cpuFrameTime;
                    mainSum+=f.cpuMainThreadFrameTime;
                    cpuCount++;
                }
                if(f.gpuFrameTime>0 && f.gpuFrameTime<500)
                {
                    gpuSum+=f.gpuFrameTime;
                    gpuCount++;
                }
            }
        }
        if(Time.frameCount%240==0)
        {
            Debug.Log($"Valley timing CPU {cpuCount} {cpuSum/System.Math.Max(cpuCount,1):F3} ms main {mainSum/System.Math.Max(cpuCount,1):F3} ms GPU {gpuCount} {gpuSum/System.Math.Max(gpuCount,1):F3} ms");
            cpuSum=gpuSum=mainSum=0;
            cpuCount=gpuCount=0;
        }
    }
#endif
}
