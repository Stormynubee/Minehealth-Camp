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


if __name__ == '__main__':
    unittest.main()
