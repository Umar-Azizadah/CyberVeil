using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Standalone -cvTest -cvPad only. Show a synthetic Continue slot and
        // drive the live menu / gameplay input path without touching user saves.
        Gamepad padProbe;
        int padStep,chosen;
        bool held;
        float probeWait=.8f;
        void ReleasePad()
        {
            if(padProbe!=null&&padProbe.added)InputSystem.RemoveDevice(padProbe);
            padProbe=null;
        }
        void CheckPad(float raw)
        {
            if(padStep==0)profile.inducted=true;
            if(held){
                InputSystem.QueueStateEvent(padProbe,new GamepadState());
                held=false;
            }
            probeWait-=raw;
            if(probeWait>0)return;
            if(padStep>0){
                bool valid=pad&&blinkCD<=0;
                valid&=padStep switch{
                    1=>page==Page.Title&&replaceRun,
                    2=>page==Page.Title&&!replaceRun,
                    3 or 4=>page==Page.Draft,
                    5=>page==Page.Run&&run.awakened==chosen&&run.relics==chosen&&run.corruption==1,
                    7 or 9=>page==Page.Run,
                    6=>page==Page.Map,
                    8=>page==Page.Pause,
                    _=>false
                };
                if(padStep==10)valid=pad&&page==Page.Run&&blinkCD>0;
                if(!valid||padStep==10){
                    Debug.Log($"QA pad {(valid?"PASS":"FAIL")} step {padStep} page {page} controller {pad} cooldown {blinkCD:F2}");
                    ReleasePad();FinishTest(valid?0:5);
                    return;
                }
            }
            if(padStep==3)chosen=run.offers[1];
            var key=padStep switch{
                0=>GamepadButton.West,
                1=>GamepadButton.East,
                3=>GamepadButton.RightShoulder,
                4=>GamepadButton.North,
                5=>GamepadButton.Select,
                7=>GamepadButton.Start,
                _=>GamepadButton.South
            };
            // South after pause and South for a deliberate Blink must be
            // separate edges. Insert a neutral frame between every button.
            held=true;
            InputSystem.QueueStateEvent(padProbe,new GamepadState().WithButton(key));
            padStep++;
            probeWait=.16f;
        }
    }
}
