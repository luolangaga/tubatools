"""Offline policy and entry-point tests: no external transport or real secrets."""
import hashlib
import json
import os
from pathlib import Path
import unittest
from unittest.mock import patch
import sync_gitcode_release as s


SHA = "a" * 40
OLD = "b" * 40
TAG = "v2.0.1"
FILES = {name: name.encode("utf-8") for name in s.EXPECTED_201}
EXPECTED = {name: (len(data), hashlib.sha256(data).hexdigest()) for name, data in FILES.items()}
BODY = "Complete notes\n![Guide](https://raw.githubusercontent.com/luolangaga/tubatools/commit/guide.jpg)\n| SHA256 |\n" + "\n".join(f"| {name} | {checksum} |" for name, (_, checksum) in EXPECTED.items())
RELEASE = {"name": "CE 2.0.1", "tag_name": TAG, "target_commitish": SHA, "body": BODY,
           "draft": False, "prerelease": False, "assets": [
               {"name": name, "size": size, "digest": "sha256:" + digest, "state": "uploaded"}
               for name, (size, digest) in EXPECTED.items()]}


def remote_item(name, contents=None):
    size, dgst = EXPECTED[name] if contents is None else (len(contents), hashlib.sha256(contents).hexdigest())
    return {"name": name, "type": "attach", "size": size, "digest": "sha256:" + dgst}


class Policy(unittest.TestCase):
    def test_exact_seven_source_attachments(self):
        self.assertEqual(s.gh_assets(RELEASE, TAG), EXPECTED)

    def test_private_store_attachments_and_drafts_fail_closed(self):
        bad = {**RELEASE, "assets": RELEASE["assets"] + [{"name": "Tuba.msix", "state": "uploaded", "size": 10, "digest": "c" * 64}]}
        with self.assertRaises(s.SyncError): s.gh_assets(bad, TAG)
        with self.assertRaises(s.SyncError): s.gh_assets({**RELEASE, "draft": True}, TAG)
        with self.assertRaises(s.SyncError): s.gh_assets({**RELEASE, "assets": RELEASE["assets"][:-1]}, TAG)

    def test_remote_source_archives_ignored_and_duplicates_conflict(self):
        first = next(iter(EXPECTED))
        assets = [{"name": "v2.0.1.zip", "type": "source"}, remote_item(first)]
        self.assertEqual(s.remote_assets({"assets": assets}, EXPECTED), {first: EXPECTED[first]})
        for wrong in [{**assets[-1], "digest": "0" * 64}, {**assets[-1], "size": 1},
                      {**assets[-1], "name": "private.msix"}, assets[-1]]:
            with self.assertRaises(s.SyncError): s.remote_assets({"assets": assets + [wrong]}, EXPECTED)

    def test_source_push_is_non_force_exact_tag_and_master(self):
        before = {"refs/heads/master": OLD}
        is_ancestor = lambda a, b: a == b or (a, b) == (OLD, SHA)
        self.assertEqual(s.plan_source_sync(before, TAG, SHA, SHA, is_ancestor),
                         [f"{SHA}:refs/heads/master", f"refs/tags/{TAG}:refs/tags/{TAG}"])
        self.assertEqual(s.plan_source_sync({"refs/heads/master": SHA, f"refs/tags/{TAG}": SHA}, TAG, SHA, SHA, is_ancestor), [])
        with self.assertRaises(s.SyncError): s.plan_source_sync({**before, f"refs/tags/{TAG}": OLD}, TAG, SHA, SHA, is_ancestor)
        with self.assertRaises(s.SyncError): s.plan_source_sync({"refs/heads/master": "c"*40}, TAG, SHA, SHA, is_ancestor)

    def test_never_roll_back_newer_master(self):
        newer = "c" * 40
        self.assertEqual(s.plan_source_sync({"refs/heads/master": newer}, TAG, SHA, SHA,
                                           lambda a, b: (a, b) == (SHA, newer)), [f"refs/tags/{TAG}:refs/tags/{TAG}"])

    def test_signed_destination_restrictions(self):
        for url in ("https://file.gitcode.com/bucket/path?signature=abc", "https://file.atomgit.com/upload", "https://gitcode-attach.obs.cn-south-1.myhuaweicloud.com/upload"):
            self.assertTrue(s.allowed_upload_url(url))
        for url in ("http://file.gitcode.com/upload", "https://file.gitcode.com.evil.invalid/upload", "https://evil.invalid/upload", "https://user@file.gitcode.com/upload", "https://file.gitcode.com:81/upload"):
            self.assertFalse(s.allowed_upload_url(url))

    def test_complete_metadata_includes_original_image_and_hashes(self):
        p = s.release_payload(RELEASE, TAG, SHA, "latest")
        self.assertEqual(p["body"], BODY)
        self.assertEqual(p["target_commitish"], SHA)
        self.assertEqual(p["release_status"], "latest")
        with self.assertRaises(s.SyncError): s.release_payload({**RELEASE, "body": "Missing checksums"}, TAG, SHA, "latest")


class EntryPoint(unittest.TestCase):
    def test_resume_from_matching_attachment_and_verify_all_before_success(self):
        first = sorted(FILES)[0]
        state = {"tag_name": TAG, "target_commitish": SHA, "release_status": "latest", "name": "old", "body": "pending",
                 "assets": [remote_item(first)]}
        calls = []

        def command(*args, env=None):
            if args[:2] == ("gh", "api"):
                return json.dumps(RELEASE)
            if args[:2] == ("git", "rev-parse"):
                return SHA
            if args[:3] == ("gh", "release", "download"):
                name = args[args.index("--pattern") + 1]
                directory = Path(args[args.index("--dir") + 1])
                (directory / name).write_bytes(FILES[name]); calls.append(("download", name)); return ""
            self.fail(f"Unexpected command {args[0]}")

        def upload(token, tag, path):
            self.assertEqual(path.read_bytes(), FILES[path.name])
            calls.append(("upload", path.name)); state["assets"].append(remote_item(path.name))

        def api(token, path, method="GET", payload=None, missing=False):
            self.assertEqual(method, "PATCH"); self.assertEqual(payload["body"], BODY)
            calls.append(("patch", path)); state.update(payload); return state

        with patch.dict(os.environ, {"GITHUB_REPOSITORY": s.GITHUB, "RELEASE_TAG": TAG, "RELEASE_PRERELEASE": "false", "GITCODE_ACCESS_TOKEN": "dummy-test-only"}), \
             patch.object(s, "run", side_effect=command), patch.object(s, "get_release", side_effect=lambda *_: state), \
             patch.object(s, "sync_source", side_effect=lambda *args: calls.append(("source", SHA))), \
             patch.object(s, "upload_one", side_effect=upload), patch.object(s, "api", side_effect=api):
            s.main()
        self.assertEqual({n for op, n in calls if op == "upload"}, set(FILES)-{first})
        self.assertEqual({n for op, n in calls if op == "download"}, set(FILES)-{first})
        self.assertEqual(s.remote_assets(state, EXPECTED), EXPECTED)
        self.assertEqual(state["body"], BODY)
        self.assertLess(calls.index(("source", SHA)), next(i for i, c in enumerate(calls) if c[0] == "upload"))
        self.assertEqual(calls[-1][0], "patch")

    def test_wrong_source_bytes_stop_before_source_or_release_mutation(self):
        def command(*args, env=None):
            if args[:2] == ("gh", "api"): return json.dumps(RELEASE)
            if args[:2] == ("git", "rev-parse"): return SHA
            if args[:3] == ("gh", "release", "download"):
                (Path(args[args.index("--dir")+1]) / args[args.index("--pattern")+1]).write_bytes(b"corrupt")
                return ""
            self.fail("Unexpected command")
        with patch.dict(os.environ, {"GITHUB_REPOSITORY": s.GITHUB, "RELEASE_TAG": TAG, "RELEASE_PRERELEASE": "false", "GITCODE_ACCESS_TOKEN": "dummy-test-only"}), \
             patch.object(s, "run", side_effect=command), patch.object(s, "get_release", return_value=None), \
             patch.object(s, "sync_source") as sync, patch.object(s, "upload_one") as upload, patch.object(s, "api") as api:
            with self.assertRaises(s.SyncError): s.main()
            sync.assert_not_called(); upload.assert_not_called(); api.assert_not_called()


if __name__ == "__main__":
    unittest.main()
