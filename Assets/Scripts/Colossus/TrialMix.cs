using System.IO;
using UnityEngine;

namespace CyberVeil.Colossus
{
    // Optional -cvTest -cvMix diagnostic. Only the game listener is sampled.
    internal sealed class TrialMix : MonoBehaviour
    {
        float[] samples;
        int rate;
        volatile int written;
        public int Milliseconds=>(int)(1000L*written/rate);

        void Awake(){
            rate=AudioSettings.outputSampleRate;
            samples=new float[rate*17];
        }

        void OnAudioFilterRead(float[] data,int channels){
            var buffer=samples;
            if(buffer==null||channels<1)return;
            int n=written;
            for(int i=0;i<data.Length&&n<buffer.Length;i+=channels){
                float sum=0;
                for(int j=0;j<channels;j++)sum+=data[i+j];
                buffer[n++]=sum/channels;
            }
            written=n;
        }

        public void Save(string folder){
            int count=written;
            if(count==0){Debug.LogWarning("No QA mix output");return;}
            using var wav=new BinaryWriter(File.Create(Path.Combine(folder,"Combat.wav")));
            wav.Write(0x46464952);wav.Write(36+count*2);wav.Write(0x45564157);
            wav.Write(0x20746D66);wav.Write(16);wav.Write((short)1);wav.Write((short)1);
            wav.Write(rate);wav.Write(rate*2);wav.Write((short)2);wav.Write((short)16);
            wav.Write(0x61746164);wav.Write(count*2);
            for(int i=0;i<count;i++)wav.Write((short)(Mathf.Clamp(samples[i],-1,1)*32767));
        }
    }
}
