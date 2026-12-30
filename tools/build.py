"""Rebuild VistaPlus with the Python standard library. No Windows input is sent."""
import argparse
import collections
from pathlib import Path
import re
import string

ROOT = Path(__file__).resolve().parents[1]
NAME = "CocoCombo-VistaPlus.mcr"
HEADER = [
    "COMMENT : VISTA PLUS. Pole, 1 sprinkler. F10 lub Esc stop.",
    "COMMENT : F9 skos/gora. F7 podglad. F6 stopy. Home obrot.",
    "COMMENT : F1 zielony kokos. F2 kopanie. F3 Haste. F4 tylko Combo. F5 reset. F8 limit.",
]
ALIASES = (
    "using IP=System.IntPtr;using Z=System.Int32;using f=System.Boolean;"
    "using o=System.Int64;using e=System.Byte;"
    "using XI=System.Runtime.InteropServices.DllImportAttribute;"
    "using XT=System.Threading.Thread;"
)
FIXED = {
    "true": "Tt", "false": "Ff", "int": "Z", "bool": "f", "long": "o",
    "byte": "e", "DllImport": "XI", "Thread": "XT",
}
# Preserve language keywords, the public entry point and external API names.
RESERVED = set("""
Application CharSet ClientToScreen CloseHandle Copy CreateCompatibleDC CreateDIBSection
CreateWindowEx DeleteDC DeleteObject DestroyWindow Dispose DllImport DoEvents
EntryPointNotFoundException ExactSpelling Exception Ff Forms GdiFlush GetAsyncKeyState
GetClientRect GetCursorPos GetDC GetFileName GetForegroundWindow GetTickCount64
GetWindowThreadProcessId IO IP In IntPtr InteropServices IsChild IsIconic LayoutKind Length
Main Marshal OpenProcess Path Program QueryFullProcessImageNameW ReleaseDC Runtime
SelectObject SendInput Sequential SetCursorPos SetStretchBltMode SetThreadDpiAwarenessContext
SetWindowText Size Sleep Standard StretchBlt StringBuilder StructLayout System Text Thread
Threading Timer ToLowerInvariant ToString Tt Unicode WindowFromPoint Windows XI XT Z Zero
abstract as base bool break byte case catch char checked class const continue decimal default
delegate dll do double e else enum event explicit extern f false finally fixed float for
foreach goto if implicit in int interface internal is lock long namespace new null o object
operator out override params private protected public readonly ref return sbyte sealed short
sizeof stackalloc static string struct switch this throw timeBeginPeriod timeEndPeriod true
try typeof uint ulong unchecked unsafe ushort using virtual void volatile while
""".split())


def rename(source, names):
    return re.sub(r'"[^"]*"|\b[A-Za-z_]\w*\b', lambda m: names.get(m[0], m[0]), source)


def build():
    """Compact this particular C# source into a single Jitbit action."""
    source = (ROOT / "src/Program.cs").read_text(encoding="utf-8")
    source = re.sub(r"/\*(?! Standard Windows).*?\*/", "", source, flags=re.S)
    source = re.sub(r"([{};]) +", r"\1", " ".join(source.split()))
    plain = re.sub(r'"[^"]*"', "", source)
    words = collections.Counter(re.findall(r"\b[A-Za-z_]\w*\b", plain))
    if words.keys() & set(FIXED.values()):
        raise ValueError("A source identifier collides with a type alias")
    suffixes = [""] + list(string.ascii_lowercase + string.digits + string.ascii_uppercase)
    names = (a + b for b in suffixes for a in string.ascii_letters
             if a + b not in RESERVED and a + b not in words)
    mapping = {word: next(names) for word, _ in words.most_common()
               if word not in RESERVED and len(word) > 1}
    mapping.update(FIXED)
    reverse = {value: key for key, value in mapping.items()}
    marker = "public class Program{"
    short = marker + "const f Tt=true,Ff=false;"
    action = ALIASES + rename(source, mapping).replace("IntPtr", "IP").replace(marker, short)
    expanded = action.removeprefix(ALIASES).replace(short, marker).replace("IP", "IntPtr")
    if len(reverse) != len(mapping) or rename(expanded, reverse) != source:
        raise ValueError("Identifier round trip failed")
    if len(action) >= 32550 or " : " in action:
        raise ValueError("Action exceeds this build's size budget or contains a delimiter")
    lines = HEADER + ["RUN CSHARP : " + action]
    return ("\r\n".join(lines) + "\r\n").encode("ascii")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Compare with the published macro")
    args = parser.parse_args()
    data = build()
    if args.check:
        if data != (ROOT / NAME).read_bytes():
            raise SystemExit("The published macro differs from the build")
        print(f"Verified {NAME} ({len(data)} bytes)")
    else:
        dest = ROOT / "build" / NAME
        dest.parent.mkdir(exist_ok=True)
        dest.write_bytes(data)
        print(dest)
