from pathlib import Path
import pefile
from capstone import Cs, CS_ARCH_X86, CS_MODE_64

path = Path(r"f:\AI\tool\rucha_zip\tools\easycrypt\install\EasyCryptEx.exe")
data = path.read_bytes()
pe = pefile.PE(str(path))
file_off = data.find(b"$EZC")
print("file_off", hex(file_off), data[file_off - 16 : file_off + 48].hex())

text = next(s for s in pe.sections if s.Name.startswith(b".text"))
base = pe.OPTIONAL_HEADER.ImageBase + text.VirtualAddress
code = data[text.PointerToRawData : text.PointerToRawData + text.SizeOfRawData]
# disassemble window around file_off mapped into text
rel = file_off - text.PointerToRawData
start = max(0, rel - 80)
blob = code[start : rel + 120]
md = Cs(CS_ARCH_X86, CS_MODE_64)
for insn in md.disasm(blob, base + start):
    mark = " <<<" if insn.address <= base + rel < insn.address + insn.size else ""
    print(f"0x{insn.address:x}: {insn.mnemonic} {insn.op_str}{mark}")

# Also search for CryptEncrypt import thunk usage - print nearby strings VERSION FILE
for s in pe.sections:
    if b"rdata" in s.Name:
        r = data[s.PointerToRawData : s.PointerToRawData + s.SizeOfRawData]
        for needle in [b"//VERSION", b"//FILE64", b"//FILE", b"EasyCrypt"]:
            i = r.find(needle)
            print(needle, hex(i) if i >= 0 else None, r[i : i + 40] if i >= 0 else None)
