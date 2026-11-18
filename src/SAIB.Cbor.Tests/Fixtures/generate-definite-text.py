"""Generate or verify the local X34 fixture offline with cbor2==5.8.0 (pure and C)."""
import argparse
from hashlib import sha256
from importlib.metadata import version
from io import BytesIO
import json
from pathlib import Path

import _cbor2
import cbor2
from cbor2._decoder import CBORDecoder as PureDecoder
from cbor2._types import CBORDecodeValueError as PureDecodeValueError

PIN = '5.8.0'
VECTORS = {
    'overlong': ('62C080', False),
    'surrogate': ('63EDA080', False),
    'truncated-scalar': ('62F09F', False),
    'stray-continuation': ('780180', False),  # Extended length argument (1).
    'numeric-prefix': ('623180', False),
    'four-byte': ('64F09F9880', True),
    'bom': ('63EFBBBF', True),
    'empty': ('60', True),
    'numeric': ('623432', True),
}


def fixture():
    assert version('cbor2') == PIN
    rows = []
    for name, (hex_input, valid) in VECTORS.items():
        wire = bytes.fromhex(hex_input)
        outputs = []
        for decoder in (_cbor2.CBORDecoder, PureDecoder):
            stream = BytesIO(wire + b'\x18\x2a')
            instance = decoder(stream)
            try:
                value = instance.decode()
            except (cbor2.CBORDecodeValueError, PureDecodeValueError, UnicodeDecodeError):
                assert not valid, (name, decoder)
                value = None
            else:
                assert valid and isinstance(value, str), (name, decoder)
                assert instance.decode() == 42, (name, decoder)
            outputs.append(value)
        assert outputs[0] == outputs[1], name
        rows.append({'id': name, 'hex': hex_input, 'sha256': sha256(wire).hexdigest(), 'value': outputs[0]})
    source = {'repository': 'https://github.com/agronholm/cbor2', 'version': PIN,
              'path': 'cbor2/_decoder.py and source/decoder.c', 'license': 'MIT', 'input': 'synthetic'}
    return (json.dumps({'oracle': source, 'vectors': rows}, ensure_ascii=True, indent=2) + '\n').encode('utf-8')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify', action='store_true', help='Check the committed fixture without rewriting it.')
    args = parser.parse_args()
    path = Path(__file__).with_name('definite-text.json')
    content = fixture()
    if args.verify:
        assert path.read_bytes() == content, 'definite-text.json does not match cbor2 output'
    else:
        path.write_bytes(content)
    print(f'cbor2 {PIN} pure and C: {len(VECTORS)} vectors; manifest SHA-256 {sha256(content).hexdigest()}')
