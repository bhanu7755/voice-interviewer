export async function startMicCapture(onFrame: (pcm: Uint8Array) => void): Promise<() => void> {
  const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
  const audioContext = new AudioContext({ sampleRate: 16000 });
  await audioContext.audioWorklet.addModule("/pcm-worklet.js");

  const source = audioContext.createMediaStreamSource(stream);
  const workletNode = new AudioWorkletNode(audioContext, "pcm-worklet-processor");
  workletNode.port.onmessage = (event: MessageEvent<ArrayBuffer>) => {
    onFrame(new Uint8Array(event.data));
  };

  // Deliberately not connected to audioContext.destination — we never want to hear our own mic input.
  source.connect(workletNode);

  let stopped = false;
  return () => {
    if (stopped) {
      return;
    }
    stopped = true;

    workletNode.port.onmessage = null;
    source.disconnect();
    workletNode.disconnect();
    stream.getTracks().forEach((track) => track.stop());
    void audioContext.close();
  };
}
