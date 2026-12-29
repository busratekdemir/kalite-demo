#!/usr/bin/env python3
"""Yayındaki iki hesabın parolasını yeniler ve bir kez ekrana yazar.

Pakete yalnız parola özeti girer. Yerel demo hesapları değişmez.
    python3 deploy/parola.py             Her hesaba ayrı rastgele parola
    python3 deploy/parola.py 'PAROLA'    İki hesaba da seçilen parola
"""
import base64
import hashlib
import json
import os
import secrets
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "artifacts/yayin/deploy/accounts.env"
# Birbirine benzeyen karakterler (0-o, 1-l-i) yok.
LETTERS = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKMNPQRSTUVWXYZ23456789"


def password():
    return "-".join("".join(secrets.choice(LETTERS) for _ in range(5)) for _ in range(4))


def digest(text):
    """ASP.NET Core PasswordHasher v3 biçimi: PBKDF2, HMAC-SHA512, 100.000 tur."""
    salt, rounds = os.urandom(16), 100_000
    key = hashlib.pbkdf2_hmac("sha512", text.encode(), salt, rounds, 32)
    return base64.b64encode(b"\x01" + struct.pack(">III", 2, rounds, len(salt)) + salt + key).decode()


accounts = json.loads((ROOT / "src/Quality.Web/appsettings.Development.json").read_text())["Accounts"]
lines = []
for i, account in enumerate(accounts):
    new = sys.argv[1] if len(sys.argv) > 1 else password()
    account["PasswordHash"] = digest(new)
    lines += [f"Accounts__{i}__{key}='{value}'" for key, value in account.items()]
    print(f"{account['User']}: {new}")
OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.touch(mode=0o600)
OUT.chmod(0o600)
OUT.write_text("\n".join(lines) + "\n")
