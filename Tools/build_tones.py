"""Generate the four Wire sound-emitter samples without any external sound assets."""
import json
import math
from pathlib import Path
import struct
import uuid
import wave

ROOT = Path(__file__).resolve().parents[1] / "Assets" / "swire" / "tones"
RATE = 44100
FREQUENCY = 440


def metadata(path):
    guid = uuid.uuid5(uuid.NAMESPACE_URL, f"swire/tones/{path.name}")
    Path(str(path) + ".meta").write_text(json.dumps({"guid": str(guid)}, indent=2) + "\n")


def tone(name, sample):
    path = ROOT / (name + ".wav")
    # One second, whole periods. Taper the ends to avoid clicks on one-shot playback.
    samples = (round(6000 * sample((i * FREQUENCY % RATE) / RATE)
                     * min(1, i / 128, (RATE - 1 - i) / 128)) for i in range(RATE))
    with wave.open(str(path), "wb") as stream:
        stream.setparams((1, 2, RATE, RATE, "NONE", "not compressed"))
        stream.writeframes(struct.pack(f"<{RATE}h", *samples))
    metadata(path)
    event = path.with_suffix(".sound")
    event.write_text(json.dumps({
        "UI": False, "Volume": "1", "Pitch": "1", "Decibels": 70,
        "Sounds": [f"swire/tones/{name}.vsnd"], "DistanceAttenuation": True, "Distance": 1500,
    }, indent=2) + "\n")
    metadata(event)


if __name__ == "__main__":
    ROOT.mkdir(exist_ok=True)
    tone("square", lambda x: 1 if x < .5 else -1)
    tone("saw", lambda x: 2 * x - 1)
    tone("triangle", lambda x: 1 - 4 * abs(x - .5))
    tone("sine", lambda x: math.sin(math.tau * x))
