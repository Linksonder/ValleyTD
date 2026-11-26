# Unity collaboration

- Edit code and project files directly. Perform compilation checks without desktop automation.
- The user controls their PC and all app UI. Never take control of the desktop, bring windows to the foreground, send keystrokes, or click on their behalf. This includes Unity refreshes.
- If a Unity refresh or visual check is needed, ask the user to do it. Give one concrete action and what to look for. Ask for a short description or one focused screenshot when needed.
- Be clear about what you verified and what still needs a visual check.

# Valley TD validation and token budget

- Keep token usage and validation effort low; the user has a limited subscription budget.
- Focus on scripting and implementation. After code changes, run one appropriate compile check and report the result.
- If compilation fails, fix the errors and recompile as needed.
- Leave gameplay, visual verification, and broader testing to the user. Do not routinely add or run tests, regression suites, repeated log scans, or extra verification passes.
- Run additional checks only when the user requests them, a concrete problem requires investigation, or a higher-priority instruction requires them. Keep them narrowly scoped.
- Keep progress updates and final reports concise. State what changed, whether compilation passed, and any specific manual check still needed.