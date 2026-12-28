#if UNITY_EDITOR_WIN
using System;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

// Optional recording from the actual play camera. The keyboard pilot controls
// capture timing. No second camera and no post-produced sound or shot edits.
internal sealed class TerminusReel : IDisposable
{
    readonly RenderTexture target;
    readonly Texture2D frame;
    readonly MediaEncoder encoder;
    readonly bool recording;
    int frames,samples;
    float peak;
    double energy;

    public TerminusReel(string filename)
    {
        const int width=1600,height=900;
        var video=new VideoTrackAttributes
        {
            frameRate=new MediaRational(30),width=width,height=height,bitRateMode=VideoBitrateMode.High
        };
        target=new RenderTexture(width,height,24);
        frame=new Texture2D(width,height,TextureFormat.RGBA32,false);
        recording=AudioSettings.speakerMode==AudioSpeakerMode.Stereo && AudioRenderer.Start();
        try
        {
            encoder=recording?new MediaEncoder(filename,video,new AudioTrackAttributes
                {sampleRate=new MediaRational(AudioSettings.outputSampleRate),channelCount=2,language="und"}):
                new MediaEncoder(filename,video);
        }
        catch
        {
            if(recording)AudioRenderer.Stop();
            UnityEngine.Object.Destroy(target);
            UnityEngine.Object.Destroy(frame);
            throw;
        }
    }
    public void Take(Camera camera)
    {
        var active=RenderTexture.active;
        var prior=camera.targetTexture;
        try
        {
            camera.targetTexture=target;
            camera.Render();
            RenderTexture.active=target;
            frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            frame.Apply(false);
            if(!encoder.AddFrame(frame))throw new InvalidOperationException("Video frame "+frames);
            frames++;
        }
        finally
        {
            camera.targetTexture=prior;
            RenderTexture.active=active;
        }
        if(!recording)return;
        int count=AudioRenderer.GetSampleCountForCaptureFrame();
        if(count<=0)return;
        using var audio=new NativeArray<float>(count*2,Allocator.Temp);
        if(!AudioRenderer.Render(audio) || !encoder.AddSamples(audio))throw new InvalidOperationException("Audio frame "+frames);
        for(int i=0;i<audio.Length;i++)
        {
            float v=audio[i];
            peak=Mathf.Max(peak,Mathf.Abs(v));
            energy+=v*v;
        }
        samples+=count;
    }
    public void Dispose()
    {
        if(recording)AudioRenderer.Stop();
        target.Release();
        UnityEngine.Object.Destroy(target);
        UnityEngine.Object.Destroy(frame);
        encoder.Dispose();
        Debug.Log($"[Cloud movie] frames={frames} stereo={recording} samples={samples} at {AudioSettings.outputSampleRate} Hz peak={peak:F5} rms={Math.Sqrt(energy/Math.Max(1,2*samples)):F6}");
    }
}
#endif
