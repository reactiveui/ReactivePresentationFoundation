// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace OperationsDashboard.App;

/// <summary>Provides a self-contained browser graphics and sound demonstration.</summary>
internal static class BrowserMediaFixture
{
    /// <summary>Gets the HTML document loaded by the browser laboratory.</summary>
    internal const string Html = """
        <!doctype html><html><head><meta http-equiv="X-UA-Compatible" content="IE=edge"><meta charset="utf-8"><title>Local graphics and sound</title>
        <style>body{font:16px sans-serif;background:#e6f2ff;color:#14243c;padding:10px}h2,p{margin:4px 0}
        canvas{border:1px solid #14243c;touch-action:none}button{font:inherit;padding:5px;margin:4px}</style>
        </head><body><h2>Local graphics and sound</h2>
        <p>Click or drag on the canvas to change its color. Start the tone to check audio, then stop it.</p>
        <div><button id="start" onclick="startTone()">Start tone</button><button id="stop" onclick="stopTone()">Stop tone</button><span id="audio">Tone stopped</span></div>
        <canvas id="scene" width="280" height="120"></canvas>
        <p><span id="graphics">Checking WebGL…</span> · <span id="pointer">Pointer events: 0</span></p>
        <script>
        var scene=document.getElementById('scene'), gl=null, pointerCount=0, audioContext=null, oscillator=null, gainNode=null, toneStarted=false, audioStatus='stopped', audioGeneration=0;
        try { gl=scene.getContext('webgl',{preserveDrawingBuffer:true})||scene.getContext('experimental-webgl',{preserveDrawingBuffer:true}); } catch(e) { gl=null; }
        function paint(r,g,b){if(!gl)return;gl.viewport(0,0,scene.width,scene.height);gl.clearColor(r,g,b,1);gl.clear(gl.COLOR_BUFFER_BIT);}
        function graphicsState(){return gl?'ready':'unavailable';}
        function graphicsBlue(){if(!gl)return false;var pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);return pixel[2]>pixel[0]&&pixel[2]>pixel[1]&&pixel[3]===255;}
        function graphicsDiagnostic(){if(!gl)return 'unavailable';var pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
            return [pixel[0],pixel[1],pixel[2],pixel[3]].join(',')+' error='+gl.getError()+' size='+gl.drawingBufferWidth+'x'+gl.drawingBufferHeight+
                ' preserve='+gl.getContextAttributes().preserveDrawingBuffer;}
        function graphicsImmediate(){paint(0.15,0.3,0.7);return graphicsDiagnostic();}
        function pointerState(){return pointerCount;}
        document.getElementById('graphics').textContent=gl?'WebGL ready':'WebGL is unavailable in this browser';
        paint(0.15,0.3,0.7);
        function changeColor(event){pointerCount++;document.getElementById('pointer').textContent='Pointer events: '+pointerCount;
            var box=scene.getBoundingClientRect();paint(Math.max(0,Math.min(1,(event.clientX-box.left)/box.width)),0.7,0.25);}
        scene.addEventListener('mousedown',changeColor);
        scene.addEventListener('mousemove',function(event){if(event.buttons)changeColor(event);});
        function setAudioStatus(status,message){audioStatus=status;document.getElementById('audio').textContent=message;}
        function toneState(){return audioStatus;}
        function disconnectTone(){if(oscillator){if(toneStarted)oscillator.stop();oscillator.disconnect();oscillator=null;toneStarted=false;}if(gainNode){gainNode.disconnect();gainNode=null;}}
        function failTone(e){disconnectTone();setAudioStatus('failed','Audio failed: '+(e&&e.message?e.message:'could not start'));}
        function resumeTone(generation){
            function reportState(){if(generation!==audioGeneration)return;if(audioContext.state==='running')setAudioStatus('running','Audio context running');
                else setAudioStatus('suspended','Audio context is '+audioContext.state);}
            function reportFailure(e){if(generation===audioGeneration)failTone(e);}
            if(audioContext.state==='running')reportState();
            else if(audioContext.resume){setAudioStatus('starting','Starting audio context');var pending=audioContext.resume();
                if(pending&&pending.then)pending.then(reportState,reportFailure);else reportState();}
            else reportState();
        }
        function startTone(){
            if(oscillator){if(audioStatus==='suspended'){try{resumeTone(audioGeneration);}catch(e){failTone(e);}}return audioStatus;}
            var Audio=window.AudioContext||window.webkitAudioContext;
            if(!Audio){setAudioStatus('unavailable','Web Audio is unavailable in this browser');return audioStatus;}
            var generation=++audioGeneration;
            try {
                if(!audioContext||audioContext.state==='closed')audioContext=new Audio();oscillator=audioContext.createOscillator();gainNode=audioContext.createGain();
                gainNode.gain.value=0.05;oscillator.frequency.value=440;oscillator.connect(gainNode);gainNode.connect(audioContext.destination);oscillator.start();toneStarted=true;
                resumeTone(generation);
            } catch(e){failTone(e);}
            return audioStatus;
        }
        function stopTone(){audioGeneration++;disconnectTone();setAudioStatus('stopped','Tone stopped');return audioStatus;}
        window.addEventListener('unload',function(){stopTone();if(audioContext)audioContext.close();});
        </script></body></html>
        """;
}
