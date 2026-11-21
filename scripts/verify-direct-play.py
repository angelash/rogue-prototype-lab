"""Verify the six 2026-11-21 Windows releases without extracting files or modifying Git.

    python scripts/verify-direct-play.py --git-ref HEAD
    python scripts/verify-direct-play.py --git-ref HEAD --no-packages
"""

import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
import zipfile

sys.dont_write_bytecode = True
from create_first_batch_config import PROJECTS

ROOT = Path(__file__).resolve().parents[1]
GAMES = {"013": ("proto-013-ring-toss", "RingTossWorkshop", ""), **PROJECTS}
SOURCE_DIRS = ("Assets", "Packages", "ProjectSettings")


def require(condition, detail):
    if not condition:
        raise ValueError(detail)


def git(*args, data=None):
    cmd = subprocess.run(["git", *args], cwd=ROOT, input=data, capture_output=True)
    require(cmd.returncode == 0, cmd.stderr.decode(errors="replace").strip())
    return cmd.stdout


def check_inventory(actual, expected, label):
    missing = sorted(set(expected) - set(actual))
    extra = sorted(set(actual) - set(expected))
    require(not missing and not extra, f"{label}: missing={missing[:5]}, extra={extra[:5]}")


def git_tree(revision, paths):
    output = git("ls-tree", "-r", "-z", revision, "--", *paths)
    tree = {}
    for record in output.split(b"\0"):
        if record:
            info, path = record.decode().split("\t", 1)
            _, kind, oid = info.split()
            require(kind == "blob", "expected a Git blob: " + path)
            tree[path] = oid
    return tree


def verify_sources(project, declared, revision):
    paths = sorted(f for base in SOURCE_DIRS for f in (project / base).rglob("*") if f.is_file())
    names = [f.relative_to(project).as_posix() for f in paths]
    require(names, "empty source inventory")
    check_inventory(names, declared, "working source inventory")
    inputs = "\n".join(f.relative_to(ROOT).as_posix() for f in paths) + "\n"
    blobs = git("hash-object", "--stdin-paths", data=inputs.encode()).decode().splitlines()
    require(len(blobs) == len(names), "incomplete Git hash-object result")
    for name, blob in zip(names, blobs):
        require(blob == declared[name], f"working source differs from manifest: {name}")
    if revision:
        prefix = project.relative_to(ROOT).as_posix() + "/"
        tree = git_tree(revision, [prefix + d for d in SOURCE_DIRS])
        committed = {path[len(prefix):]: oid for path, oid in tree.items()}
        check_inventory(committed, declared, "revision source inventory")
        for name, expected in declared.items():
            require(committed[name] == expected, f"revision source differs from manifest: {name}")


def verify_tests(report, metadata):
    run = ET.parse(report).getroot()
    cases = list(run.iter("test-case"))
    require(run.tag == "test-run" and run.get("result") == "Passed" and cases, "empty or failed test run")
    require(int(run.get("total")) == int(run.get("passed")) == len(cases)
            and run.get("failed") == "0" and all(t.get("result") == "Passed" for t in cases),
            "a test was skipped or failed, or the totals do not match the test cases")
    for key, value in metadata.items():
        require(run.get(key) == value, "test metadata differs from report: " + key)
    return len(cases)


def verify_evidence_revision(evidence, files, revision):
    relative = [(evidence / name).relative_to(ROOT).as_posix() for name in files]
    working = git("hash-object", "--stdin-paths", data=("\n".join(relative) + "\n").encode()).decode().splitlines()
    committed = git_tree(revision, relative)
    check_inventory(committed, relative, "revision evidence")
    for path, oid in zip(relative, working):
        require(committed[path] == oid, "revision evidence differs from working report: " + path)


def sha256(stream):
    digest = hashlib.sha256()
    for chunk in iter(lambda: stream.read(1024 * 1024), b""):
        digest.update(chunk)
    return digest.hexdigest()


def verify_release(number, revision, no_packages):
    folder, product, _ = GAMES[number]
    base = ROOT / "prototypes" / folder
    project = base / "game" / product
    evidence = ROOT / "docs/development" / ("proto-" + number)
    if number in ("032", "051", "027"):
        evidence /= "evidence-direct-play" if number == "051" else "evidence-direct-play-0.3.1"
        manifest_name, report = "build-manifest.json", "test-results.xml"
    else:
        evidence /= "riverside-evidence" if number == "013" else "direct-input-evidence"
        manifest_name, report = "release.json", "editmode.xml" if number == "013" else "tests.xml"
    m = json.loads((evidence / manifest_name).read_text(encoding="utf-8-sig"))
    passed = verify_tests(evidence / report, m.get("tests", {}))
    verify_sources(project, m["sourceGitBlobs"], revision)
    if revision:
        verify_evidence_revision(evidence, [manifest_name, report], revision)
    summary = m.get("summary", m.get("build"))
    require(summary["result"] == "Succeeded" and summary["errors"] == 0, "unsuccessful build")
    entries = {f["path"]: f for f in m["files"]}
    require(len(entries) == len(m["files"]), "duplicate path in manifest")
    for path, entry in entries.items():
        parts = PurePosixPath(path).parts
        require(parts and not PurePosixPath(path).is_absolute() and ".." not in parts
                and "\\" not in path and ":" not in path, "invalid package member: " + path)
        require(entry["bytes"] >= 0 and re.fullmatch(r"[0-9a-f]{64}", entry["sha256"]), "invalid file digest: " + path)
    for name in (product + ".exe", "UnityPlayer.dll", product + "_Data/globalgamemanagers", "build-summary.json"):
        require(name in entries and entries[name]["bytes"] > 0, "missing player component: " + name)
    package = m["package"]
    if isinstance(package, str):
        archive = (base / "Builds" / package).resolve()
        size, digest = m["zipBytes"], m["zipSha256"]
    else:
        archive = (ROOT / package["zip"]).resolve()
        size, digest = package["bytes"], package["sha256"]
        require(package["fileCount"] == len(entries), "archive file count differs from manifest")
    require(archive.is_relative_to(base) and archive.suffix == ".zip" and size > 0
            and re.fullmatch(r"[0-9a-f]{64}", digest), "invalid archive metadata")
    if not no_packages:
        require(archive.stat().st_size == size, "ZIP size differs: " + str(archive))
        with archive.open("rb") as stream:
            require(sha256(stream) == digest, "ZIP digest differs: " + str(archive))
        with zipfile.ZipFile(archive) as z:
            members = [i for i in z.infolist() if not i.is_dir()]
            check_inventory({i.filename for i in members}, entries, "ZIP file inventory")
            require(len(members) == len(entries), "duplicate ZIP member")
            for info in members:
                e = entries[info.filename]
                with z.open(info) as stream:
                    require(info.file_size == e["bytes"] and sha256(stream) == e["sha256"],
                            "ZIP member differs: " + info.filename)
            require(json.loads(z.read("build-summary.json").decode("utf-8-sig")) == summary,
                    "packed build summary differs from manifest")
            with z.open(product + ".exe") as stream:
                require(stream.read(2) == b"MZ", "invalid Windows executable")
    print(f"{number} OK | tests {passed} | sources {len(m['sourceGitBlobs'])} | files {len(entries)} | {archive.name}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--git-ref", help="also verify the full source tree at this Git revision")
    parser.add_argument("--no-packages", action="store_true", help="verify source, test reports and manifest metadata without local ZIP files")
    args = parser.parse_args()
    revision = None
    if args.git_ref:
        try:
            revision = git("rev-parse", "--verify", "--end-of-options", args.git_ref + "^{commit}").decode().strip()
        except ValueError as exc:
            parser.error(f"invalid Git revision {args.git_ref!r}: {exc}")
    failures = 0
    for number in sorted(GAMES):
        try:
            verify_release(number, revision, args.no_packages)
        except (OSError, KeyError, TypeError, ValueError, ET.ParseError, zipfile.BadZipFile) as exc:
            failures += 1
            print(f"{number} FAILED: {exc}", file=sys.stderr)
    print(("Source and evidence only" if args.no_packages else "Source, evidence and ZIP contents") +
          (f" | Git {revision}" if revision else " | working tree") + f" | {len(GAMES) - failures}/{len(GAMES)} passed")
    return int(bool(failures))


if __name__ == "__main__":
    sys.exit(main())
