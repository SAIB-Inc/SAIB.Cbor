"""Generate or verify the local X31 fixture with cbor2==5.8.0; no network."""
import argparse
from hashlib import sha256
from importlib.metadata import version
from io import BytesIO
import json
from pathlib import Path

import cbor2
from cbor2._decoder import CBORDecoder as PureDecoder

PIN = '5.8.0'
# Handcrafted RFC 8949 §3.2.3 examples; x30-text is the reported reproducer.
VECTORS = {
    'x30-text': ('7F616162C3A963E282ACFF', None),
    'text-empty-chunks': ('7F6062C3A960FF', None),
    'text-zero-chunks': ('7FFF', None),
    'text-number': ('7F61316132FF', None),
    'text-char': ('7F62C3A9FF', None),
    'byte-empty-chunk': ('5F4200FF404281FFFF', None),
    'byte-zero-chunks': ('5FFF', None),
    'text-byte-mismatch': ('7F61614162FF', 4),
    'byte-text-mismatch': ('5F41016162FF', 4),
    'text-nested': ('7F61617FFFFF', 4),
    'byte-nested': ('5F41015FFFFF', 4),
    'text-split-code-point': ('7F61C361A9FF', 2),
    'text-truncated-last-chunk': ('7F6261C3FF', 2),
    'text-split-multibyte-chunk': ('7F6261C361A9FF', 2),
    'text-invalid-after-valid': ('7F616163E282FFFF', 4),
}


def fixture():
    assert version('cbor2') == PIN
    result = []
    for name, (hex_input, offset) in VECTORS.items():
        wire = bytes.fromhex(hex_input)
        is_text = wire[0] == 0x7F
        stream = BytesIO(wire + b'\x18\x2a')
        row = {'id': name, 'hex': hex_input, 'sha256': sha256(wire).hexdigest(), 'text': is_text}
        if offset is None:
            value = cbor2.loads(wire)
            decoder = PureDecoder(stream)
            assert decoder.decode() == value and stream.tell() == len(wire) and decoder.decode() == 42
            row.update(value=value if is_text else value.hex().upper(),
                       wireLength=len(wire), definiteLength=len(cbor2.dumps(value)))
        else:
            for decode in (lambda: cbor2.CBORDecoder(stream).decode(), lambda: PureDecoder(BytesIO(wire)).decode()):
                try:
                    decode()
                except (ValueError, cbor2.CBORDecodeValueError):
                    pass
                else:
                    raise AssertionError(f'{name}: cbor2 accepted malformed data')
            row['offset'] = offset  # SAIB's position convention, not a cbor2 output.
        result.append(row)
    source = {'repository': 'https://github.com/agronholm/cbor2', 'version': PIN,
              'path': 'cbor2/_decoder.py and source/decoder.c', 'license': 'MIT',
              'input': 'Synthetic, except x30-text copied from the X30 defect reproducer'}
    return json.dumps({'oracle': source, 'vectors': result}, ensure_ascii=True, indent=2) + '\n'


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify', action='store_true')
    args = parser.parse_args()
    path = Path(__file__).with_name('indefinite-strings.json')
    content = fixture()
    if args.verify:
        assert path.read_text(encoding='utf-8') == content
    else:
        path.write_text(content, encoding='utf-8')
    print(f'cbor2 {PIN}: {len(VECTORS)} checked vectors; sha256 {sha256(content.encode()).hexdigest()}')
