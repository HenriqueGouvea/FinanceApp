#!/usr/bin/env bash
# Fails a pull request that doesn't bump the app version (see "Versioning" in CLAUDE.md):
# ApplicationVersion (the Android versionCode) must be master's + 1, and ApplicationDisplayVersion higher than master's.
# Usage: check-version-bump.sh [base-ref], base-ref defaulting to origin/master.
set -euo pipefail

csproj=FinanceApp/FinanceApp.csproj
base_ref="${1:-origin/master}"

read_prop() { sed -n "s:.*<$1>\(.*\)</$1>.*:\1:p" | head -n 1; }

head_name=$(read_prop ApplicationDisplayVersion < "$csproj")
head_code=$(read_prop ApplicationVersion < "$csproj")
base_csproj=$(git show "$base_ref:$csproj")
base_name=$(read_prop ApplicationDisplayVersion <<< "$base_csproj")
base_code=$(read_prop ApplicationVersion <<< "$base_csproj")

echo "master: $base_name ($base_code), this branch: $head_name ($head_code)"

if [[ ! "$head_name" =~ ^([0-9]+)\.([0-9]+)\.([0-9]+)$ ]]; then
  echo "::error file=$csproj::ApplicationDisplayVersion '$head_name' must look like 1.2.3"
  exit 1
fi

expected_code=$((base_code + 1))
if [[ "$head_code" != "$expected_code" ]]; then
  echo "::error file=$csproj::Set ApplicationVersion to $expected_code (master has $base_code). Every pull request bumps the version; if master moved on, merge it and bump again."
  exit 1
fi

# 1.0.0 (1) was a placeholder from before versioning started at 0.0.x, so the first bump goes down.
if [[ "$base_name" == "1.0.0" && "$base_code" == "1" ]]; then
  exit 0
fi

highest=$(printf '%s\n%s\n' "$base_name" "$head_name" | sort -V | tail -n 1)
if [[ "$head_name" == "$base_name" || "$highest" != "$head_name" ]]; then
  IFS=. read -r major minor patch <<< "$base_name"
  echo "::error file=$csproj::Set ApplicationDisplayVersion to $major.$minor.$((patch + 1)) (master has $base_name)."
  exit 1
fi
