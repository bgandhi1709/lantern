#!/usr/bin/env bash
# Deletes a feature branch's finished workflow runs and its deployment records, so the Actions page shows main only.
#   scripts/clean-branch-actions.sh [branch]   default: the current branch
# The runs on the branch's latest commit stay: they are the checks the merge needs. Run it again after the merge to take
# those too (the branch is then gone from origin, so every run of it is finished history).
set -euo pipefail

branch="${1:-$(git rev-parse --abbrev-ref HEAD)}"
[ "$branch" != "main" ] || { echo "Refusing: main keeps its runs and deployments." >&2; exit 1; }
repo=$(gh repo view --json nameWithOwner -q .nameWithOwner)
keep=$(git ls-remote origin "refs/heads/${branch}" | cut -f1)

deleted=0
for pass in 1 2 3 4 5; do
  ids=$(gh api "repos/${repo}/actions/runs?branch=${branch}&status=completed&per_page=100" \
    -q ".workflow_runs[] | select(.head_sha != \"${keep}\") | .id")
  [ -n "$ids" ] || break
  for id in $ids; do
    if gh api -X DELETE "repos/${repo}/actions/runs/${id}" >/dev/null 2>&1; then deleted=$((deleted + 1)); fi
  done
done

removed=0
for id in $(gh api "repos/${repo}/deployments?ref=${branch}&per_page=100" --paginate -q '.[].id'); do
  gh api -X POST "repos/${repo}/deployments/${id}/statuses" -f state=inactive >/dev/null 2>&1 || true
  if gh api -X DELETE "repos/${repo}/deployments/${id}" >/dev/null 2>&1; then removed=$((removed + 1)); fi
done

left=$(gh api "repos/${repo}/actions/runs?branch=${branch}&per_page=100" -q '.total_count')
echo "${branch}: deleted ${deleted} runs and ${removed} deployments; ${left} runs left (the latest commit's checks)."
