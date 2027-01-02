"""Check the public settings included in both Boss Trail bundles."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('configure', Path(__file__).resolve().parents[1] / 'updates/configure.py')
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class RoomConfigTest(unittest.TestCase):
    def test_public_fields_only(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = root / 'input.json'
            public = dict(url='https://example.supabase.co', publishableKey='sb_publishable_test')
            sync = dict(public, table='camp_boss_sync')
            source.write_text(json.dumps(dict(sync, owner='private', pairingCode='private')))
            module.configure(source, root)
            self.assertEqual(json.loads((root / 'cloud.json').read_text()), sync)
            self.assertEqual(json.loads((root / 'duoConfig.json').read_text()), dict(public, guestOnly=False))
            source.write_text(json.dumps(dict(sync, turnEnabled=True, TURN_API_TOKEN='private')))
            module.configure(source, root)
            self.assertEqual(json.loads((root / 'duoConfig.json').read_text()), dict(public, guestOnly=False, turnEnabled=True))
            for invalid in [dict(publishableKey='sb_secret_example'), dict(url='http://example.supabase.co'),
                            dict(table='other')]:
                source.write_text(json.dumps(dict(sync, **invalid)))
                with self.assertRaises(ValueError):
                    module.configure(source, root)


if __name__ == '__main__':
    unittest.main()
