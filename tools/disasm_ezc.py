from pathlib import Path
import pefile
from capstone import Cs, CS_ARCH_X86, CS_MODE_64

path = Path(r"f:\AI\tool\rucha_zip\tools\easycrypt\install\EasyCryptEx.exe")
data = path.read_bytes()
pe = pefile.PE(str(path))
needle = b"$EZC"
file_off = data.find(needle)
print("file_off", hex(file_off))
# map to RVA
rva = None
for s in pe.sections:
    start = s.PointerToRawData
    end = start + s.SizeOfRawData
    if start <= file_off < end:
        rva = s.VirtualAddress + (file_off - start)
        print("section", s.Name, "rva", hex(rva))
        break

# find lea/mov referencing this rva in .text (absolute or rip-relative)
text = None
for s in pe.sections:
    if s.Name.startswith(b".text"):
        text = s
        break
code = data[text.PointerToRawData:text.PointerToRawData+text.SizeOfRawData]
base = pe.OPTIONAL_HEADER.ImageBase + text.VirtualAddress
md = Cs(CS_ARCH_X86, CS_MODE_64)
md.detail = True
hits = []
for insn in md.disasm(code, base):
    if insn.op_str and hex(pe.OPTIONAL_HEADER.ImageBase + rva)[2:] in insn.op_str.replace("0x",""):
        hits.append(insn)
    # rip-relative: check if disp points to string
    if insn.mnemonic in ("lea", "mov") and "rip" in insn.op_str:
        # compute target
        pass

# better: scan for rip-relative loads targeting rva
import struct
target_va = pe.OPTIONAL_HEADER.ImageBase + rva
print("target_va", hex(target_va))
refs = []
i = 0
while i < len(code) - 7:
    # lea reg, [rip+disp32] = 48 8d xx disp32 OR 4c 8d
    b0 = code[i]
    if b0 in (0x48, 0x4C) and code[i+1] == 0x8D and (code[i+2] & 0xC7) == 0x05:
        disp = struct.unpack_from("<i", code, i+3)[0]
        rip = base + i + 7
        dest = rip + disp
        if dest == target_va:
            refs.append((hex(base+i), hex(dest)))
    i += 1
print("lea refs", refs[:20], "count", len(refs))
# disassemble 80 bytes before first ref
if refs:
    addr = int(refs[0][0], 16)
    start = addr - base - 64
    blob = code[start:start+160]
    for insn in md.disasm(blob, addr - 64):
        print(f"0x{insn.address:x}: {insn.mnemonic} {insn.op_str}")
