from pathlib import Path
import pefile
from capstone import Cs, CS_ARCH_X86, CS_MODE_64

path = Path(r"f:\AI\tool\rucha_zip\tools\easycrypt\install\EasyCryptEx.exe")
data = path.read_bytes()
pe = pefile.PE(str(path))
text = next(s for s in pe.sections if s.Name.startswith(b".text"))
base = pe.OPTIONAL_HEADER.ImageBase + text.VirtualAddress
code = data[text.PointerToRawData : text.PointerToRawData + text.SizeOfRawData]
# Window covering header write at 0x14000bef1
start_va = 0x14000B800
end_va = 0x14000C200
start = start_va - base
blob = code[start : end_va - base]
md = Cs(CS_ARCH_X86, CS_MODE_64)
for insn in md.disasm(blob, start_va):
    print(f"0x{insn.address:x}: {insn.mnemonic} {insn.op_str}")
