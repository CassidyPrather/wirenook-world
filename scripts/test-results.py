#!/usr/bin/env python3
"""Prints a Unity Test Framework results file (NUnit 3 XML) as one line per
test, with the message and the top of the stack trace of each failure.

Usage: test-results.py <results.xml>

Exit status: 0 when every test passed, 1 when any failed or none ran.
"""

import sys
import xml.etree.ElementTree as ElementTree


def main():
    if len(sys.argv) != 2:
        print(__doc__.strip(), file=sys.stderr)
        return 2

    root = ElementTree.parse(sys.argv[1]).getroot()
    cases = list(root.iter("test-case"))
    failed = 0
    for case in cases:
        result = case.get("result", "?")
        seconds = float(case.get("duration", "0") or 0)
        print(f"  {result:<12} {case.get('fullname')} ({seconds:.1f}s)")
        if result in ("Passed", "Skipped", "Inconclusive"):
            continue
        failed += 1
        for tag in ("message", "stack-trace"):
            node = case.find(f"failure/{tag}")
            if node is not None and node.text:
                for line in node.text.strip().splitlines()[:12]:
                    print(f"      {line}")

    passed = sum(1 for case in cases if case.get("result") == "Passed")
    print(f"tests: {passed} passed, {failed} failed, {len(cases) - passed - failed} skipped, {len(cases)} total")
    return 1 if failed or not cases else 0


if __name__ == "__main__":
    sys.exit(main())
