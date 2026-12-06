# Trendo – Motiv freistellen mit U-2-Net / IS-Net (Qin et al., Apache-2.0) als ONNX-Modell über onnxruntime (MIT), eigener Prozess, nur Prozessor.
# Aufruf: python trendo_freisteller.py <repo (unbenutzt)> <modell.onnx> <u2net|isnet> <bild> <maske.png>
# Ausgabe: Graustufen-Maske in Fotogröße (0 = Hintergrund, 255 = Motiv) und eine Zeile JSON (nur ASCII): breite, hoehe, ms.
# Vorverarbeitung wie in der öffentlichen Beschreibung der Modelle: u2net 320 x 320, Werte durch das Maximum, ImageNet-Mittelwert/-Streuung;
# isnet 1024 x 1024, Mittelwert 0,5, Streuung 1,0. Ausgabe auf 0..1 gestreckt und auf die Fotogröße zurückgerechnet.
import json
import sys
import time
from pathlib import Path


def main() -> int:
    if len(sys.argv) != 6:
        print("Aufruf: trendo_freisteller.py <repo> <modell.onnx> <u2net|isnet> <bild> <maske.png>", file=sys.stderr)
        return 2
    model, art, src, out = Path(sys.argv[2]), sys.argv[3], Path(sys.argv[4]), Path(sys.argv[5])
    if art not in ("u2net", "isnet"):
        print("Art muss u2net oder isnet sein.", file=sys.stderr)
        return 2
    if not model.is_file() or not src.is_file():
        print("Modell oder Bild fehlt.", file=sys.stderr)
        return 2
    import numpy as np
    import onnxruntime as ort
    from PIL import Image

    t0 = time.perf_counter()
    try:
        img = Image.open(src)
        img.load()
    except Exception as e:  # beschädigte oder fremde Datei
        print(f"Bild nicht lesbar: {e}", file=sys.stderr)
        return 3
    rgb = img.convert("RGB")
    w, h = rgb.size
    if w * h > 100_000_000:
        print("Bild zu groß (über 100 Megapixel).", file=sys.stderr)
        return 3
    size = 320 if art == "u2net" else 1024
    mean = (0.485, 0.456, 0.406) if art == "u2net" else (0.5, 0.5, 0.5)
    std = (0.229, 0.224, 0.225) if art == "u2net" else (1.0, 1.0, 1.0)
    x = np.asarray(rgb.resize((size, size), Image.LANCZOS), dtype=np.float32)
    x = x / max(float(np.max(x)), 1e-6)
    for c in range(3):
        x[:, :, c] = (x[:, :, c] - mean[c]) / std[c]
    x = np.ascontiguousarray(x.transpose(2, 0, 1))[None].astype(np.float32)

    sess = ort.InferenceSession(str(model), providers=["CPUExecutionProvider"])
    pred = sess.run(None, {sess.get_inputs()[0].name: x})[0]
    pred = pred[0, 0] if pred.ndim == 4 else pred[0]
    lo, hi = float(np.min(pred)), float(np.max(pred))
    pred = (pred - lo) / (hi - lo) if hi > lo else np.zeros_like(pred)
    mask = Image.fromarray((pred * 255).clip(0, 255).astype(np.uint8)).resize((w, h), Image.LANCZOS)
    out.parent.mkdir(parents=True, exist_ok=True)
    mask.save(out)
    print(json.dumps({"breite": w, "hoehe": h, "ms": round((time.perf_counter() - t0) * 1000)}))
    return 0


if __name__ == "__main__":
    sys.exit(main())
