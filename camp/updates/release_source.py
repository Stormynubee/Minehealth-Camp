"""Pin a release to reviewed Git source and publish it before updating the feed."""
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
REMOTE = 'https://github.com/Stormynubee/Minehealth-Camp'


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT, text=True).strip()


def source_commit(stage=None):
    sha = git('rev-parse', 'HEAD')
    if git('branch', '--show-current') != 'main':
        raise SystemExit('Prepare releases from main.')
    if git('status', '--porcelain', '--untracked-files=all', '--', 'camp'):
        raise SystemExit('Review and commit pending Camp changes before releasing.')
    if stage is not None:
        marker = stage / 'source.sha'
        if not marker.is_file() or marker.read_text().strip() != sha:
            raise SystemExit('Release source changed or missing. Rebuild from the current commit.')
    return sha


def push_source(sha, cli):
    # Use the same authenticated GitHub account and repository as the feed.
    helper = 'gh.exe' if Path(cli).name == 'gh.exe' else 'gh'
    git('-c', 'credential.helper=', '-c', f'credential.helper=!{helper} auth git-credential',
        'push', REMOTE, sha + ':refs/heads/main')
    if git('ls-remote', '--exit-code', REMOTE, 'refs/heads/main').split()[0] != sha:
        raise SystemExit('GitHub main differs from the build. Feed publication stopped.')


if __name__ == '__main__':
    print(source_commit(Path(sys.argv[1]) if len(sys.argv) > 1 else None))
