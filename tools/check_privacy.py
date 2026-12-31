#!/usr/bin/env python3
"""Pre-merge gate: privacy, license and network-boundary checks.

Run locally with:  python3 tools/check_privacy.py
Exits non-zero when a tracked file contains credentials, personal network
identifiers, incompatible license text, or DNS/proxy mutation commands.
"""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEXT_EXT = {'.cs', '.ps1', '.py', '.md', '.yml', '.yaml', '.xaml', '.manifest', '.ini', '.txt'}
SKIP_DIRS = {'.git', 'dist', 'dist-test'}

# Known safe literals in our own code/docs (loopback, Windows hotspot LAN gateway,
# assembly version string, standard Windows Shell COM and application manifest IDs).
IP_WHITELIST = {'127.0.0.1', '192.168.137.1', '1.0.0.0'}
GUID_WHITELIST = {
    '00021401-0000-0000-c000-000000000046',
    '000214f9-0000-0000-c000-000000000046',
    '8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a',
    '1f676c76-80e1-4239-95bb-83d0f6d0da78',
    '4a2f28e3-53b9-4441-ba9c-d69d4a4a6e38',
}

RULES = [
    ('credential', re.compile(r'ghp_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|'
                              r'BEGIN (?:RSA |OPENSSH |EC |DSA )?PRIVATE KEY', re.I)),
    ('ipv4', re.compile(r'\b(?:\d{1,3}\.){3}\d{1,3}\b')),
    ('mac', re.compile(r'\b(?:[0-9a-fA-F]{2}:){5}[0-9a-fA-F]{2}\b')),
    ('guid', re.compile(r'\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-'
                        r'[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b')),
]

LICENSE_RULES = [
    ('incompatible-license', re.compile(r'GPL-3|GNU General Public License|Apache License 2\.0', re.I)),
    ('dns-proxy-mutation', re.compile(r'set dnsservers|netsh interface ipv4 set|'
                                      r'netsh winhttp set proxy|SetDnsServers', re.I)),
]


def iter_files():
    for dirpath, dirnames, filenames in os.walk(ROOT):
        dirnames[:] = [d for d in dirnames if d not in SKIP_DIRS]
        for name in filenames:
            ext = os.path.splitext(name)[1].lower()
            if ext in TEXT_EXT:
                yield os.path.join(dirpath, name)


def main():
    problems = []
    for path in iter_files():
        rel = os.path.relpath(path, ROOT).replace('\\', '/')
        try:
            with open(path, 'r', encoding='utf-8', errors='replace') as f:
                for lineno, line in enumerate(f, 1):
                    for name, rx in RULES:
                        for m in rx.finditer(line):
                            val = m.group(0)
                            low = val.lower()
                            if name == 'ipv4' and low in IP_WHITELIST:
                                continue
                            if name == 'guid' and low in GUID_WHITELIST:
                                continue
                            problems.append(f'{rel}:{lineno}: {name} -> {val}')
                    if rel.startswith(('src/', 'installer/')):
                        for name, rx in LICENSE_RULES:
                            if rx.search(line):
                                problems.append(f'{rel}:{lineno}: {name}')
        except OSError as exc:
            problems.append(f'{rel}: read error: {exc}')

    for required in ('LICENSE', 'NOTICE.md'):
        if not os.path.isfile(os.path.join(ROOT, required)):
            problems.append(f'{required}: missing (MIT attribution required)')
    license_path = os.path.join(ROOT, 'LICENSE')
    if os.path.isfile(license_path) and 'MIT License' not in open(license_path, encoding='utf-8', errors='replace').read():
        problems.append('LICENSE: MIT License text missing')

    if problems:
        print('Privacy / license gate FAILED:')
        for p in problems:
            print('  ' + p)
        print('Remove credentials, personal network identifiers (SSID, IP, MAC, adapter GUID),')
        print('incompatible license code, or DNS/proxy mutation commands before merging.')
        return 1
    print('Privacy / license gate OK')
    return 0


if __name__ == '__main__':
    sys.exit(main())
