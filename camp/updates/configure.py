"""Configure a staged Boss Trail client with public relay settings only."""
import json
from pathlib import Path
import re
import sys


def configure(source, dest):
    settings = json.loads(source.read_text(encoding='utf-8-sig'))
    url = settings.get('url', '')
    key = settings.get('publishableKey', '')
    if not re.fullmatch(r'https://[a-z0-9]+\.supabase\.co', url) or not re.fullmatch(r'sb_publishable_[\w-]+', key):
        raise ValueError('Expected a Supabase project URL and publishable key')
    if settings.get('table') != 'camp_boss_sync':
        raise ValueError('Expected the Boss Trail sync table')
    public = dict(url=url, publishableKey=key)
    (dest / 'cloud.json').write_text(json.dumps(dict(public, table='camp_boss_sync')))
    if settings.get('turnEnabled') is True:
        public['turnEnabled'] = True
    (dest / 'duoConfig.json').write_text(json.dumps(dict(public, guestOnly=False)))


if __name__ == '__main__':
    configure(Path(sys.argv[1]), Path(sys.argv[2]))
