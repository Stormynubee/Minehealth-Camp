"""Exercise source publication against a disposable local Git remote."""
import importlib.util
from pathlib import Path
import subprocess
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('release_source', Path(__file__).resolve().parents[1] / 'updates/release_source.py')
release = importlib.util.module_from_spec(spec)
spec.loader.exec_module(release)


class ReleaseTest(unittest.TestCase):
    def test_publish(self):
        with tempfile.TemporaryDirectory() as temp:
            root = release.ROOT = Path(temp)
            release.REMOTE = str(root / 'remote.git')
            git = release.git
            git('init', '-q', '-b', 'main')
            git('init', '-q', '--bare', release.REMOTE)
            git('config', 'user.email', 'test@example.org')
            git('config', 'user.name', 'Release test')
            (root / 'camp').mkdir()
            app = root / 'camp/app'
            app.write_text('first')
            git('add', 'camp')
            git('commit', '-qm', 'first')
            first = release.source_commit()
            (root / 'source.sha').write_text(first)
            release.push_source(release.source_commit(root), 'gh')
            self.assertEqual(git('ls-remote', release.REMOTE, 'main').split()[0], first)
            app.write_text('second')
            with self.assertRaises(SystemExit):
                release.source_commit(root)
            git('commit', '-qam', 'second')
            with self.assertRaises(SystemExit):
                release.source_commit(root)
            second = release.source_commit()
            release.push_source(second, 'gh')
            with self.assertRaises(subprocess.CalledProcessError):
                release.push_source(first, 'gh')
            self.assertEqual(git('ls-remote', release.REMOTE, 'main').split()[0], second)

    def test_combined_release(self):
        import base64
        import json
        import runpy
        import sys
        from unittest.mock import patch

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            native, web = root/'native', root/'web'
            for dest in (native, web):
                (dest/'feed').mkdir(parents=True)
            for host in ('windows', 'android', 'miso'):
                (native/'feed'/f'native-{host}.txt').write_text('30732')
                (native/'feed'/f'native-{host}.bin').write_bytes(b'apk or exe')
            for platform, folder in [('windows','pc'), ('android','mobile')]:
                (web/'feed'/f'{platform}.json').write_text('{"revision":19}')
                (web/'feed'/f'{platform}.bin').write_bytes(b'web')
                for assets in (web/('androidbuild' if platform=='android' else '')/'web',
                               native/folder/'camp/web'):
                    assets.mkdir(parents=True)
                    for name in ('app.js','updates.js'):
                        (assets/name).write_text(platform)
            published = []
            def api(args, input=None):
                route = args[2].split('/Minehealth-Camp/')[1]
                body = None if input is None else json.loads(input)
                if route.startswith('git/ref/'):
                    return b'{"object":{"sha":"previous"}}'
                if route=='git/commits/previous':
                    return b'{"tree":{"sha":"base"}}'
                if route=='git/trees/base':
                    return b'{"tree":[{"path":"native-windows.txt"}]}'
                if route.startswith('contents/'):
                    value = b'30731' if 'native-' in route else b'{"revision":18}'
                    return json.dumps({'content':base64.b64encode(value).decode()}).encode()
                if route=='git/trees':
                    self.assertEqual(body['base_tree'],'base')
                    self.assertEqual({i['path'] for i in body['tree']},
                                     {p.name for stage in (native,web) for p in (stage/'feed').iterdir()})
                elif route=='git/commits':
                    self.assertEqual(body['parents'],['previous'])
                    self.assertIn('Source: fixture',body['message'])
                elif route.startswith('git/refs/'):
                    self.assertFalse(body['force'])
                    self.assertIn('PATCH',args)
                    published.append(route)
                else:
                    self.assertEqual(route,'git/blobs')
                return b'{"sha":"published"}'

            script = Path(release.__file__).with_name('publish.py')
            with patch.dict(sys.modules,release_source=release), \
                 patch.object(sys,'argv',[str(script),str(native),'--combined',str(web)]), \
                 patch.object(release,'source_commit',return_value='fixture') as pin, \
                 patch.object(release,'push_source') as push, \
                 patch.object(subprocess,'check_output',side_effect=api):
                runpy.run_path(str(script))
                self.assertEqual([x.args[0] for x in pin.call_args_list], [native,web])
                push.assert_called_once()
                (native/'mobile/camp/web/app.js').write_text('different')
                with self.assertRaisesRegex(SystemExit,'differs'):
                    runpy.run_path(str(script))
                (native/'feed/native-miso.txt').write_text('30730')
                with self.assertRaisesRegex(SystemExit,'agree'):
                    runpy.run_path(str(script))
                self.assertEqual(published,['git/refs/heads/camp-updates'])


if __name__ == '__main__':
    unittest.main()
