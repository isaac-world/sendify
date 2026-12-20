## Summary

## UI checklist

Use this list when the pull request changes the web UI.

- [ ] The screen has one clear hero and at most one primary (filled) action
- [ ] Components use semantic tokens only (no raw hex, raw px, or magic durations)
- [ ] Light and dark both look right; dark mode uses the dark accent values
- [ ] Contrast meets WCAG 2.2 AA; status is not shown by color alone
- [ ] The layout works at 200% font size (no clipping; the layout reflows)
- [ ] Touch targets are at least 48px on the web (the `target` token; 48dp on Android later); icon buttons have labels
- [ ] Loading uses a skeleton; there is no white flash; the empty state is specific and has one action; an error says what to do
- [ ] Offline and a slow network were tested
- [ ] Animations are at most 500 ms (except a rare hero), eased, and turned off when the person prefers reduced motion
- [ ] Mobile (sheet) and desktop (dialog or sidebar) layouts were both checked
- [ ] Copy is short, plain, and honest; user-facing strings use `t('key')` and exist for every launch locale
- [ ] Screenshots for a UI change are inline on the pull request (light and dark, phone and desktop)
- [ ] No code or assets are copied from GPL or unlicensed sources
