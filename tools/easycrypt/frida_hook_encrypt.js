'use strict';

function hex(buf, max) {
  max = max || buf.byteLength;
  const a = [];
  for (let i = 0; i < Math.min(max, buf.byteLength); i++)
    a.push(('0' + buf.add(i).readU8().toString(16)).slice(-2));
  return a.join('');
}

function exp(mod, name) {
  try {
    return Module.getExportByName(mod, name);
  } catch (e) {
    try {
      return Process.getModuleByName(mod).getExportByName(name);
    } catch (e2) {
      return null;
    }
  }
}

const adv = exp('advapi32.dll', 'CryptEncrypt');
const advH = exp('advapi32.dll', 'CryptHashData');
const advK = exp('advapi32.dll', 'CryptDeriveKey');
const advS = exp('advapi32.dll', 'CryptSetKeyParam');
const wf = exp('kernel32.dll', 'WriteFile');

send({ t: 'exports', CryptEncrypt: !!adv, CryptHashData: !!advH, CryptDeriveKey: !!advK, WriteFile: !!wf });

if (advH) {
  Interceptor.attach(advH, {
    onEnter(args) {
      const len = args[2].toUInt32();
      if (len > 0 && len < 512) {
        try {
          send({ t: 'CryptHashData', len: len, hex: hex(args[1], len), utf16: args[1].readUtf16String(len / 2) });
        } catch (e) {
          send({ t: 'CryptHashData', len: len, hex: hex(args[1], len) });
        }
      }
    }
  });
}

if (advK) {
  Interceptor.attach(advK, {
    onEnter(args) {
      this.alg = args[1].toUInt32();
      this.flags = args[3].toUInt32();
    },
    onLeave(retval) {
      send({ t: 'CryptDeriveKey', alg: this.alg.toString(16), flags: this.flags, ok: retval.toInt32() });
    }
  });
}

if (advS) {
  Interceptor.attach(advS, {
    onEnter(args) {
      const param = args[1].toInt32();
      send({ t: 'CryptSetKeyParam', param: param, hex: hex(args[2], 16) });
    }
  });
}

if (adv) {
  Interceptor.attach(adv, {
    onEnter(args) {
      this.pdw = args[5];
      this.buf = args[4];
      try { this.len = this.pdw.readU32(); } catch (e) { this.len = 0; }
      send({ t: 'CryptEncrypt.enter', len: this.len, hexIn: this.len ? hex(this.buf, Math.min(64, this.len)) : '' });
    },
    onLeave(retval) {
      try {
        const outLen = this.pdw.readU32();
        send({ t: 'CryptEncrypt.leave', ok: retval.toInt32(), outLen: outLen, hexOut: hex(this.buf, Math.min(64, outLen)) });
      } catch (e) {}
    }
  });
}

if (wf) {
  Interceptor.attach(wf, {
    onEnter(args) {
      const n = args[2].toUInt32();
      if (n > 0 && n < 64) {
        send({ t: 'WriteFile', n: n, hex: hex(args[1], n) });
      }
    }
  });
}

send({ t: 'ready' });
