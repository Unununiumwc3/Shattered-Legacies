"""Regression for lexical local-function resolution in the reference audit."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile

with tempfile.TemporaryDirectory() as directory:
    source = Path(directory) / 'Fixture.cs'
    source.write_text('''
class Owner { public static void Refresh() {} }
class AiGoalKind { public const int KillUnit = 2; }
class Caller {
  void Good() { void Refresh() {} Refresh(); KillUnit(null); }
  void Bad() { Refresh(); }
  void Nested() { { void Refresh() {} Refresh(); } Refresh(); }
}
''')
    result = subprocess.run(
        [sys.executable, str(Path(__file__).with_name('check_refs.py')), directory],
        capture_output=True, text=True, env=os.environ,
    )
    findings = [line for line in result.stdout.splitlines() if line.startswith('UNQUALIFIED')]
    assert result.returncode == 1, result.stdout + result.stderr
    assert len(findings) == 2, result.stdout
    assert all('Fixture.cs:6 ' in line or 'Fixture.cs:7 ' in line for line in findings), findings
print('Reference audit respects local-function blocks and WC3 natives without hiding out-of-scope calls')
