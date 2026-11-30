name: Unpack mod project

on:
  workflow_dispatch:

permissions:
  contents: write

jobs:
  unpack:
    runs-on: ubuntu-latest
    steps:
      - name: Check out repository
        uses: actions/checkout@v4

      - name: Find and extract project archive
        shell: bash
        run: |
          set -euo pipefail
          mapfile -t archives < <(find . -maxdepth 2 -type f -iname '*.zip' -not -path './.git/*')
          if [ "${#archives[@]}" -eq 0 ]; then
            echo "::error::No ZIP archive found in the repository root or one directory below."
            exit 1
          fi
          if [ "${#archives[@]}" -gt 1 ]; then
            printf '%s\\n' "${archives[@]}"
            echo "::error::More than one ZIP archive found. Keep only the intended project archive or adjust the workflow."
            exit 1
          fi
          mkdir -p .unpack-temp
          unzip -q "${archives[0]}" -d .unpack-temp
          mapfile -t entries < <(find .unpack-temp -mindepth 1 -maxdepth 1)
          if [ "${#entries[@]}" -eq 1 ] && [ -d "${entries[0]}" ]; then
            source_dir="${entries[0]}"
          else
            source_dir=".unpack-temp"
          fi
          mkdir -p YukariYakumo-RimWorld
          rsync -a --exclude='.git/' --exclude='.github/workflows/unpack-project.yml' "$source_dir"/ YukariYakumo-RimWorld/
          sudo rm -rf .unpack-temp

      - name: Commit extracted project
        shell: bash
        run: |
          set -euo pipefail
          git config user.name "github-actions[bot]"
          git config user.email "41898282+github-actions[bot]@users.noreply.github.com"
          git add -A
          if git diff --cached --quiet; then
            echo "No extracted changes to commit."
            exit 0
          fi
          git commit -m "Extract Yukari mod project from ZIP archive"
          git push
