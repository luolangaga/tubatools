"""Sync the official GitHub release to the existing GitCode download mirror.

Use normal TLS DNS, authenticated API requests without redirects, and the
official API's pre-signed PUT with no account token sent to object storage.
https://docs.gitcode.com/docs/apis/
https://docs.gitcode.com/docs/apis/get-api-v-5-repos-owner-repo-releases-tag-upload-url/
https://docs.gitcode.com/docs/apis/get-api-v-5-repos-owner-repo-releases-tag/
"""
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.parse import quote, urlencode, urlsplit
from urllib.request import HTTPRedirectHandler, Request, build_opener

OWNER = "luolangaga"
GITHUB = "luolangaga/tubatools"
GITCODE = "https://gitcode.com/luolangaga/tubatool.git"
API = "https://api.gitcode.com/api/v5/repos/luolangaga/tubatool"
TAG_RE = re.compile(r"v[0-9]+(?:\.[0-9]+){2}(?:-[A-Za-z0-9.-]+)?\Z")
SHA_RE = re.compile(r"[a-f0-9]{40}\Z")
DIGEST_RE = re.compile(r"(?:sha256:)?([a-f0-9]{64})\Z", re.I)
FILE_RE = re.compile(r"[A-Za-z0-9][A-Za-z0-9_.-]{0,180}\.(exe|zip|apk)\Z", re.I)
EXPECTED_201 = {"Tools.zip", "Tools_Lite.zip", "TubaWinUi3_Lite_2.0.1_x64.zip",
                "TubaWinUi3_Portable_2.0.1_x64.zip", "TubaWinUi3_Portable_2.0.1_arm64.zip",
                "TubaWinUi3_Setup_2.0.1_x64.exe", "TubaWinUi3_Setup_2.0.1_arm64.exe"}


class SyncError(RuntimeError):
    pass


class RefuseRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        raise SyncError(f"Unexpected HTTPS redirect (HTTP {code}); credentials not forwarded")


OPENER = build_opener(RefuseRedirect)


def require(condition, message):
    if not condition:
        raise SyncError(message)


def digest(value):
    match = DIGEST_RE.fullmatch(value or "")
    require(match is not None, "Missing or invalid SHA256 metadata")
    return match.group(1).lower()


def fingerprint(asset):
    size = asset.get("size")
    require(isinstance(size, int) and size > 0, "Missing or invalid attachment size")
    return size, digest(asset.get("digest"))


def gh_assets(release, tag):
    require(release.get("tag_name") == tag and release.get("draft") is False,
            "Source release must already be published at requested tag")
    result = {}
    for asset in release.get("assets", []):
        name = asset.get("name", "")
        # Store submissions must never be published by the public download mirror.
        require(FILE_RE.fullmatch(name) is not None, "Unexpected public attachment type; abort before transfer")
        require(name not in result and asset.get("state") == "uploaded", "Duplicate or unfinished GitHub attachment")
        result[name] = fingerprint(asset)
    require(result, "No public release attachments")
    if tag == "v2.0.1":
        require(set(result) == EXPECTED_201, "v2.0.1 must contain exactly seven approved public attachments")
    return result


def remote_assets(release, expected, pending_name=None):
    result = {}
    seen = set()
    for item in release.get("assets", []):
        if item.get("type") == "source":
            continue  # GitCode-generated source archives are not uploaded files.
        name = item.get("name", "")
        require(item.get("type") == "attach" and name in expected and name not in seen,
                "GitCode contains an unapproved or duplicate attachment; no automatic deletion")
        seen.add(name)
        if name == pending_name and (not item.get("digest") or not item.get("size")):
            continue  # A just-uploaded callback may not have computed its digest yet.
        result[name] = fingerprint(item)
        require(result[name] == expected[name], f"GitCode attachment conflicts with GitHub: {name}; no overwrite")
    return result


def allowed_upload_url(url):
    p = urlsplit(url)
    host = p.hostname or ""
    return (p.scheme == "https" and p.username is None and p.password is None
            and not p.fragment and p.port in (None, 443)
            and (host in {"file.gitcode.com", "file.atomgit.com"}
                 or re.fullmatch(r"gitcode[-a-z0-9]*\.obs\.[a-z0-9-]+\.myhuaweicloud\.com", host) is not None))


def api(token, path, method="GET", payload=None, missing=False):
    require(path.startswith("/"), "Invalid API path")
    data = None if payload is None else json.dumps(payload, ensure_ascii=False).encode("utf-8")
    headers = {"Accept": "application/json", "Authorization": f"Bearer {token}"}
    if data is not None:
        headers["Content-Type"] = "application/json"
    req = Request(API + path, data=data, headers=headers, method=method)
    attempts = 3 if method == "GET" else 1
    for i in range(attempts):
        try:
            with OPENER.open(req, timeout=90) as response:
                return json.load(response)
        except HTTPError as exc:
            if missing and exc.code == 404:
                return None
            if i + 1 == attempts or exc.code not in (429, 500, 502, 503, 504):
                raise SyncError(f"GitCode API {method} failed (HTTP {exc.code})") from None
        except (URLError, TimeoutError, OSError):
            if i + 1 == attempts:
                raise SyncError(f"GitCode API {method} connection failed") from None
        time.sleep(2 ** i)


def run(*args, env=None):
    result = subprocess.run(args, env=env, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
    if result.returncode:
        detail = result.stderr.lower()
        known = next((label for pattern, label in (("atomic", "atomic push failed"), ("non-fast-forward", "remote advanced"),
                     ("authentication", "authentication failed"), ("403", "permission denied"), ("remote rejected", "remote rejected push"),
                     ("ssl", "TLS verification failed"), ("could not resolve", "DNS resolution failed"), ("connection", "connection failed"))
                     if pattern in detail), "inspect destination before retry")
        raise SyncError(f"{args[0]} operation failed (exit {result.returncode}; {known}); no automatic force or retry")
    return result.stdout.strip()


def refs(tag):
    output = run("git", "-c", "http.followRedirects=false", "ls-remote", GITCODE,
                 "refs/heads/master", f"refs/tags/{tag}", f"refs/tags/{tag}^{{}}")
    return {key: value for value, key in (row.split() for row in output.splitlines() if row.strip())}


def plan_source_sync(remote, tag, sha, tag_object, is_ancestor):
    master = remote.get("refs/heads/master", "")
    tag_ref = f"refs/tags/{tag}"
    require(SHA_RE.fullmatch(master) is not None, "GitCode master missing; refusing to create or redirect branch")
    existing = remote.get(tag_ref)
    require(existing is None or (existing == tag_object and remote.get(tag_ref + "^{}", existing) == sha),
            "GitCode tag already names a different object; refusing to replace it")
    if master != sha:
        if is_ancestor(master, sha):
            master_update = [f"{sha}:refs/heads/master"]
        elif is_ancestor(sha, master):
            master_update = []  # A newer GitCode master is never rolled back.
        else:
            raise SyncError("GitCode master has independent/divergent history; refusing to push")
    else:
        master_update = []
    return master_update + ([] if existing else [f"{tag_ref}:{tag_ref}"])


def sync_source(tag, sha, token, directory):
    tag_ref = f"refs/tags/{tag}"
    tag_object = run("git", "rev-parse", tag_ref)
    require(SHA_RE.fullmatch(tag_object) is not None, "Invalid local tag object")
    before = refs(tag)
    def ancestor(a, b):
        return subprocess.run(["git", "merge-base", "--is-ancestor", a, b],
                              stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode == 0
    updates = plan_source_sync(before, tag, sha, tag_object, ancestor)
    if updates:
        askpass = directory / "gitcode-askpass.sh"
        askpass.write_text('#!/bin/sh\ncase "$1" in *Username*) printf "%s\\n" luolangaga;; *Password*) printf "%s\\n" "$GITCODE_ACCESS_TOKEN";; *) exit 1;; esac\n', encoding="utf-8")
        askpass.chmod(0o700)
        env = {**os.environ, "GIT_ASKPASS": str(askpass), "GIT_TERMINAL_PROMPT": "0",
               "GIT_TRACE": "0", "GIT_TRACE_CURL": "0", "GIT_CURL_VERBOSE": "0",
               "GITCODE_ACCESS_TOKEN": token}
        run("git", "-c", "credential.helper=", "-c", "http.followRedirects=false", "push",
            "--atomic", GITCODE, *updates, env=env)
    after = refs(tag)
    require(after.get(tag_ref) == tag_object and after.get(tag_ref + "^{}", tag_object) == sha,
            "GitCode tag did not converge to the published source")
    require(ancestor(sha, after.get("refs/heads/master", "")), "GitCode master does not contain published source")
    print(f"Verified GitCode source tag {tag} = {sha}; master contains release", flush=True)


def release_payload(release, tag, sha, status):
    body = release.get("body") or ""
    require(bool(body.strip()) and release.get("name"), "Missing published release notes or title")
    for name, (_, checksum) in gh_assets(release, tag).items():
        require(any(name in line and checksum in line.lower() for line in body.splitlines()),
                f"Published notes omit the exact SHA256 for {name}")
    return {"tag_name": tag, "name": release["name"], "body": body,
            "target_commitish": sha, "release_status": status}


def get_release(token, tag):
    return api(token, "/releases/" + quote(tag, safe=""), missing=True)


def verify_target(release, tag, sha):
    require(release.get("tag_name") == tag and release.get("target_commitish") == sha,
            "GitCode release target does not match exact published commit")


def verify_file(path, expected):
    with path.open("rb") as f:
        actual = path.stat().st_size, hashlib.file_digest(f, "sha256").hexdigest()
    require(actual == expected, f"Downloaded GitHub attachment failed size/SHA256: {path.name}")


def upload_one(token, tag, path):
    info = api(token, "/releases/" + quote(tag, safe="") + "/upload_url?" + urlencode({"file_name": path.name}))
    url = info.get("url", "")
    require(allowed_upload_url(url), "GitCode response proposed an unverified upload endpoint")
    headers = info.get("headers") or {}
    require(isinstance(headers, dict) and all(isinstance(k, str) and isinstance(v, str) and
            (k.lower().startswith("x-obs-") or k.lower() in {"content-type", "content-disposition"})
            for k, v in headers.items()), "Unexpected signed upload headers; account token will not be forwarded")
    headers = {**headers, "Content-Length": str(path.stat().st_size)}
    if not any(k.lower() == "content-type" for k in headers):
        headers["Content-Type"] = "application/octet-stream"
    with path.open("rb") as stream:
        req = Request(url, data=stream, headers=headers, method="PUT")
        try:
            with OPENER.open(req, timeout=180) as response:
                require(200 <= response.status < 300, "Upload returned non-success status")
        except HTTPError as exc:
            raise SyncError(f"GitCode signed upload failed (HTTP {exc.code})") from None
        except (URLError, TimeoutError, OSError):
            raise SyncError("GitCode signed upload connection failed; check server receipt before retry") from None


def poll_attachment(token, tag, sha, expected, name):
    for attempt in range(16):
        release = get_release(token, tag)
        require(release is not None, "GitCode release disappeared during upload")
        verify_target(release, tag, sha)
        available = remote_assets(release, expected, pending_name=name)
        if name in available:
            return
        if attempt < 15:
            time.sleep(8)
    raise SyncError(f"GitCode did not confirm attachment size and SHA256: {name}")


def main():
    require(os.environ.get("GITHUB_REPOSITORY") == GITHUB, "Wrong GitHub repository")
    tag = os.environ.get("RELEASE_TAG", "")
    token = os.environ.get("GITCODE_ACCESS_TOKEN", "")
    require(TAG_RE.fullmatch(tag) is not None and bool(token), "Invalid tag or missing GitCode credential")
    release = json.loads(run("gh", "api", f"repos/{GITHUB}/releases/tags/{tag}"))
    expected = gh_assets(release, tag)
    require(release.get("prerelease") == (os.environ.get("RELEASE_PRERELEASE") == "true"),
            "Requested GitCode release status must match published GitHub status")
    status = "pre" if release.get("prerelease") else "latest"
    sha = run("git", "rev-parse", f"refs/tags/{tag}^{{commit}}")
    require(SHA_RE.fullmatch(sha) is not None, "Invalid published commit")
    github_target = release.get("target_commitish", "")
    require(not SHA_RE.fullmatch(github_target) or github_target == sha, "GitHub release tag/target mismatch")
    payload = release_payload(release, tag, sha, status)
    prior = get_release(token, tag)
    if prior is not None:
        verify_target(prior, tag, sha)
        available = remote_assets(prior, expected)
    else:
        available = {}
    with tempfile.TemporaryDirectory(prefix="gitcode-release-") as tmp:
        directory = Path(tmp)
        for name, fingerprint_ in expected.items():
            if name not in available:
                run("gh", "release", "download", tag, "--repo", GITHUB, "--pattern", name, "--dir", tmp)
                verify_file(directory / name, fingerprint_)
                print(f"Verified GitHub size and SHA256: {name}", flush=True)
        # All needed source assets have been verified before a GitCode mutation.
        sync_source(tag, sha, token, directory)
        current = get_release(token, tag)
        if current is None:
            pending = {**payload, "body": "**Attachment sync in progress.**\n\n" + payload["body"]}
            current = api(token, "/releases", "POST", pending)
        verify_target(current, tag, sha)
        available = remote_assets(current, expected)
        for name in sorted(expected):
            if name in available:
                print(f"Already verified (skip): {name}", flush=True)
                continue
            path = directory / name
            require(path.is_file(), "A previously verified attachment disappeared; rerun safely")
            upload_error = None
            try:
                upload_one(token, tag, path)
            except SyncError as exc:
                upload_error = exc
            try:
                poll_attachment(token, tag, sha, expected, name)
            except SyncError:
                if upload_error is not None:
                    raise upload_error from None
                raise
            print(f"Verified uploaded GitCode size and SHA256: {name}", flush=True)
        final = get_release(token, tag)
        require(final is not None, "GitCode release disappeared")
        verify_target(final, tag, sha)
        require(remote_assets(final, expected) == expected, "Incomplete GitCode attachment inventory")
        update = {k: payload[k] for k in ("name", "body", "release_status")}
        if any(final.get(k) != v for k, v in update.items()):
            api(token, "/releases/" + quote(tag, safe=""), "PATCH", update)
        final = get_release(token, tag)
        require(final is not None, "GitCode release disappeared after final update")
        verify_target(final, tag, sha)
        require(remote_assets(final, expected) == expected, "Incomplete GitCode attachment inventory")
        require(all(final.get(k) == v for k, v in update.items()), "GitCode release metadata verification failed")
    print(f"Verified complete GitCode release {tag}: {len(expected)} matching attachments, title/body/status and exact source {sha}", flush=True)


if __name__ == "__main__":
    try:
        main()
    except SyncError as exc:
        print(f"::error::{exc}", file=sys.stderr)
        sys.exit(1)
    except Exception as exc:
        # Never log exception URLs, server bodies, signed credentials or headers.
        print(f"::error::Synchronization failed ({type(exc).__name__}); inspect public release before retrying", file=sys.stderr)
        sys.exit(1)
