# Loads VoxCPM2 on a PC with little free commit memory (Windows counts CUDA allocations against it, and the editor
# and other apps already use most of it). The model is built on the GPU in bfloat16, the base weights are NOT loaded
# as a separate 4.6 GB state dict: they're streamed from the safetensors file in 32 MB chunks straight into the
# model's own parameters. Peak extra memory: one chunk.
import json, struct
import torch
import voxcpm.model.voxcpm2 as vm2

_DT = {"BF16": torch.bfloat16, "F16": torch.float16, "F32": torch.float32, "F64": torch.float64,
       "I64": torch.int64, "I32": torch.int32, "I16": torch.int16, "I8": torch.int8, "U8": torch.uint8, "BOOL": torch.bool}
CHUNK = 32 << 20
_skipped_main = []

def _header(f):
    n = struct.unpack("<Q", f.read(8))[0]
    return json.loads(f.read(n)), 8 + n

def _read_into(f, u8, nbytes, cbuf, mv):
    off = 0
    while off < nbytes:
        k = f.readinto(mv[:min(CHUNK, nbytes - off)])
        if not k: raise IOError("unexpected end of file")
        u8[off:off + k].copy_(torch.frombuffer(cbuf, dtype=torch.uint8, count=k))
        off += k

def stream_dict(path, device="cuda"):
    """Small files (the LoRA): a normal dict, read in chunks."""
    dev = "cuda" if device in (None, "cpu") else device
    out, cbuf = {}, bytearray(CHUNK)
    mv = memoryview(cbuf)
    with open(path, "rb") as f:
        header, base = _header(f)
        for name, info in header.items():
            if name == "__metadata__": continue
            s, e = info["data_offsets"]; dt = _DT[info["dtype"]]
            g = torch.empty(e - s, dtype=torch.uint8, device=dev)
            f.seek(base + s); _read_into(f, g, e - s, cbuf, mv)
            out[name] = g.view(dt).reshape(info["shape"])
    return out

def _patched_load_file(path, device="cpu"):
    if str(path).replace("\\", "/").endswith("/model.safetensors"):
        _skipped_main.append(str(path))
        return {}            # streamed into the parameters after the model is built
    return stream_dict(path, device)

vm2.load_file = _patched_load_file

def stream_into(module, path):
    params = module.state_dict(keep_vars=True)
    cbuf = bytearray(CHUNK); mv = memoryview(cbuf)
    loaded, missing_in_model = 0, []
    with open(path, "rb") as f, torch.no_grad():
        header, base = _header(f)
        for name, info in header.items():
            if name == "__metadata__": continue
            t = params.get(name)
            if t is None: missing_in_model.append(name); continue
            s, e = info["data_offsets"]; dt = _DT[info["dtype"]]
            dst = t.data
            f.seek(base + s)
            if dst.dtype == dt and dst.is_contiguous() and dst.numel() * dst.element_size() == e - s:
                _read_into(f, dst.view(-1).view(torch.uint8), e - s, cbuf, mv)
            else:
                g = torch.empty(e - s, dtype=torch.uint8, device=dst.device)
                _read_into(f, g, e - s, cbuf, mv)
                dst.copy_(g.view(dt).reshape(info["shape"]))
                del g
            loaded += 1
    return loaded, missing_in_model

def load_voxcpm(base, **kw):
    from voxcpm.core import VoxCPM
    torch.set_default_dtype(torch.bfloat16)
    try:
        with torch.device("cuda"):
            m = VoxCPM.from_pretrained(base, load_denoiser=False, optimize=False, **kw)
    finally:
        torch.set_default_dtype(torch.float32)
    for p in _skipped_main:
        n, miss = stream_into(m.tts_model, p)
        print(f"[lowmem] streamed {n} tensors into the model, {len(miss)} not in model", flush=True)
    torch.cuda.empty_cache()
    return m
