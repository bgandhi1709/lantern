let version = 0;

export function markProgressChanged() {
  version += 1;
}

export function progressVersion() {
  return version;
}
