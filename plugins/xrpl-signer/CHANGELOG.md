## v0.6.0 — 2026-12-23

### Features
- move to Xrpl SDK 11.32.1 (#100) (af8482f)

### Other
- release: xrpl-local v0.8.0 (2b2100e)
- chore(marketplace): unlist xrpl-cloud (#101) (be76c91)

## v0.5.0 — 2026-09-16

### Features
- xrpl-x402-payments skill (stdio+cloud) + generic-prepare fix (#26) (01d1e71)

### Fixes
- validate invoiceId as Hash256 before preparing Payment (#57) (7dc7f42)
- treat literal ${VAR} placeholder text as an unset optional override (0506dee)
- strip empty .mcp.json env overrides on launch (f4519f7)
- make issuer params optional so XRP side can be omitted (c862f77)
- valid YAML frontmatter in skill descriptions (79f0d49)

### Documentation
- update untrusted-content marker format to nonce-qualified scheme (e078193)
- make the workflow the canonical release path (2591c46)
- move Install to the top for plugin users (reorder; doc links → Documentation section) (d6caaca)

### Tests
- drop the cluster-dependent noPermission acceptance test (#58) (31da7d2)

### Build / CI
- bump github/codeql-action from 3 to 4 (#29) (917045f)
- bump actions/upload-artifact from 4 to 7 (#28) (e04f3c5)
- bump actions/checkout from 6 to 7 (#27) (6377d3c)
- add workflow_dispatch to security-audit (manual re-audit; pick up fixed reusable) (a9a5eea)
- add zizmor+actionlint security-audit gate (16889e4)

### Other
- release: xrpl-local v0.7.0 (9ad37e6)
- deps: Bump mcp.injectionguard and 14 others (#59) (74db5b4)
- chore(deps)!: migrate to Xrpl 11.5.1 (#56) (8f0127b)
- Merge pull request #37 from StaticBit-io/claude/fix-placeholder-env-overrides-xrpl (3e076ef)
- Merge pull request #36 from StaticBit-io/claude/fix-xrpl-local-empty-env-override-ccc7a8 (bc8f5f7)
- Merge pull request #35 from StaticBit-io/claude/bump-mcp-auth-resourceserver-0.4.0 (c161177)
- Merge remote-tracking branch 'origin/main' into claude/bump-mcp-auth-resourceserver-0.4.0 (12256b9)
- deps: bump Mcp.Auth.ResourceServer 0.3.0 -> 0.4.0 (untrusted-content nonce hardening) (e77ad25)
- release: xrpl-local v0.6.0 (f405b59)
- Revert "release: xrpl-local v0.6.0" (4fac28e)
- release: xrpl-local v0.6.0 (44473d7)
- chore: bump mcp.skilllint pin to 0.2.0 (frontmatter validation) (5495ef4)
- release: xrpl-cloud v0.5.0 (74dab98)
- release: xrpl-local v0.5.0 (418c387)

## v0.4.3 — 2026-07-30

### Fixes
- **supersedes v0.4.2 with the actual, confirmed failure shape for this plugin's launcher — not a
  connection failure, but a silent misconfiguration.** Both v0.4.2 (this changelog) and the sibling
  `xrpl-local` fix assumed Claude Code always substitutes an unset `${VAR}` placeholder with an
  empty string. It doesn't always: reproduced by spawning `bin/signer.js` with all three declared
  overrides set to their own literal, unexpanded placeholder text, e.g.
  `XRPL_SIGNER_KEYSTORE_PATH="${XRPL_SIGNER_KEYSTORE_PATH}"`. Unlike `xrpl-local`, this did **not**
  make the signer fail to connect — `SignerOptions.ResolveFromEnvironment`'s
  `Environment.GetEnvironmentVariable(...) ?? GetDefaultKeystorePath()` only treats `null` as
  unset, so the non-empty literal placeholder text passed through as a real (if nonsensical) value:
  the signer's own startup log confirms it verbatim — `Keystore at ${XRPL_SIGNER_KEYSTORE_PATH},
  wallets=0, audit=disabled.` — a syntactically valid relative path on every target OS, so every
  wallet created under it would silently land at `./${XRPL_SIGNER_KEYSTORE_PATH}/keystore.json`
  relative to the process's cwd instead of the documented default
  `~/.staticbit-xrpl-signer/keystore.json`. `XRPL_SIGNER_PASSPHRASE`/`_FILE` degrade the same way:
  the literal placeholder text is non-empty, so it is read as *the* passphrase rather than "not
  provided" — a real, silent misconfiguration for anyone who never actually set a passphrase.
  `bin/signer.js` now strips a value that is the empty string **or** matches
  `^\$\{[A-Za-z_][A-Za-z0-9_]*\}$` — the literal `${VAR}` placeholder syntax, matched against the
  *entire* value so a real value that merely contains the substring `${` somewhere is never
  mistaken for it. One user-visible behavior change follows directly from this: a user who never
  configured a real passphrase now gets the documented `FATAL: keystore passphrase is not
  configured` message immediately (exit 2) instead of an MCP connection that "succeeds" while
  quietly pointed at the wrong keystore location — the same outcome the empty-string shape already
  produced in v0.4.2, now consistent for both shapes. A user with a genuinely-set
  `XRPL_SIGNER_PASSPHRASE` and an unset `XRPL_SIGNER_KEYSTORE_PATH` now correctly falls back to the
  real default keystore path regardless of which shape Claude Code substituted. Verified end to
  end for both cases.

## v0.4.2 — 2026-07-30

### Fixes
- launcher no longer silently overrides the default keystore location with an empty path. Affects a user who sets a real `XRPL_SIGNER_PASSPHRASE` but never customized `XRPL_SIGNER_KEYSTORE_PATH`: Claude Code substitutes an unset `${VAR}` placeholder with an empty string rather than omitting it, and `SignerOptions.ResolveFromEnvironment`'s `Environment.GetEnvironmentVariable(...) ?? GetDefaultKeystorePath()` only falls back on `null`, not on `""` — so the signer failed to start ("Keystore initialization failed", exit 3) instead of using `~/.staticbit-xrpl-signer/keystore.json`. `bin/signer.js` now strips the three declared `.mcp.json` overrides (`XRPL_SIGNER_PASSPHRASE`, `XRPL_SIGNER_PASSPHRASE_FILE`, `XRPL_SIGNER_KEYSTORE_PATH`) from the child environment when they are exactly `""`. The other two were already handled gracefully by `SignerOptions`'s own null/empty checks; this closes the one real gap and hardens the launcher to match `xrpl-local`'s fix. A genuinely-set override (any non-empty value) is unaffected.

## v0.4.1 — 2026-06-23

### Documentation
- drop stale GitHub PAT references (public marketplace needs no token) (7b2c7c8)
- neutralize maintainer-voice in RELEASE/README (drop first-person + stale 0.1.0 note) (fb197da)

### Build / CI
- bump actions/setup-dotnet from 4 to 5 in docs gates (applies #21) (1e52820)
- bump actions/checkout from 5 to 6 (84243aa)
- bump actions/setup-node from 4 to 6 (2d743ec)

### Other
- release: xrpl-local v0.4.1 (7ed26ef)
- Merge pull request #25 from StaticBit-io/dependabot/nuget/dot-config/dotnet-minor-patch-39309a9c2b (478eaa0)
- Merge pull request #20 from StaticBit-io/dependabot/github_actions/actions/setup-node-6 (b0a581b)
- Merge pull request #22 from StaticBit-io/dependabot/github_actions/actions/checkout-6 (ffbd251)
- release: xrpl-cloud v0.4.0 (b0c142e)
- release: xrpl-local v0.4.0 (3451440)
- deps: Bump mcp.fleetlint and 14 others (586cf9e)

## v0.4.0 — 2026-06-22

### Features
- signing ceremony, scoped auto-sign, memo/tainted-destination guard, submit discipline (65b3659)
- stamp default SourceTag 100010011 + full-disclosure transaction preview (78c470b)
- serve /favicon.ico so MCP connector clients show an icon (ed61cbb)
- parameterize public host (env-driven OAuth resource/issuer + register override) (c5e61ea)
- self-register via .mcp-registry.json + deploy register job (7beb5cc)

### Fixes
- make XRPL tool errors transparent via central classifier (9d69bb9)

### Documentation
- prepare repository for public launch (LICENSE, CONTRIBUTING, CoC, public install, cloud repositioning) (2746bf9)
- sync admin-alert examples to xrpl-mcp + transport/auth format (016dec3)
- migrate to staticbit.ai host + non-root build-from-source deploy (d96db32)

### Tests
- configurable integration endpoint/account + SourceTag/preview smoke assertions (5254373)

### Build / CI
- wire AdminAlerts (Enabled/BotToken/ChatId) from GitHub config (e49f5ea)
- stamp deployed commit as version; drop dead image-based deploy workflow (27cabdf)
- add non-root build-from-source deploy workflow (deploy-build) (59ba885)

### Other
- release: xrpl-cloud v0.3.3 (5f58489)
- release: xrpl-local v0.3.8 (913f6ae)
- chore(release): xrpl-cloud v0.3.2 (server serves /favicon.ico) (7e02027)
- alerts: normalize admin-alert source name to xrpl-mcp + unify StartUp metadata (7a3eeb5)
- config: migrate hosts to staticbit.ai (manifests, appsettings, registry, tests) (d256b41)
- Merge feature/cloud-mcp-onboarding: self-register onboarding + domain parameterization (65f5fe8)

## v0.3.6 — 2026-05-31

### Features
- apply UntrustedContent.Wrap to external-content tools + SECURITY.md + canary tests (Phase 4.4 Stage C) (#17) (5e9a202)
- report build version on /healthz and /readyz (2b88f23)
- structured error envelopes for all prepare-tools (f5058b7)
- xrpl-cloud uses OAuth 2.1 instead of static bearer (e6e6ce3)
- OAuth 2.1 resource server via Mcp.Auth.ResourceServer (0a575f8)

### Fixes
- point deploy.sh APP_DIR at the real host path /opt/staticbit-xrpl-mcp (182bb85)
- silence System.Net.Http.HttpClient (keeps admin-bot token out of logs) (702ecef)

### Documentation
- add Payment workflows end-to-end example (#16) (f70d10f)
- add 'What the tools cover' overview for 116-tool surface (#12) (1b7a51c)
- fix all 12 findings from cross-repo audit (2026-05-30) (77361c6)
- rewrite xrpl-cloud / xrpl-local SKILL.md bodies for the 116-tool surface (be88fe4)
- wire SKILL.md tool-count under mcp-toolsdoc markerFiles (25b66f6)
- full Russian translation of docs/DEPLOY.md (was a summary stub) (98b4b2d)
- standardize base docs under docs/ (DEPLOY/INSTALL) + add OPERATIONS (e09b5b6)
- document the live image-based CI/CD deploy (0d8f70e)
- document shared CI/CD reusable workflows in CLAUDE.md (6084274)
- add CLAUDE.md (doc conventions + tool-gen); ignore in i18n gate (2a4427a)
- xrpl-cloud is OAuth 2.1-authed, not static bearer (e4a1a95)
- migrate INSTALL/DEPLOY to OAuth 2.1 (EN+RU); signer unchanged (ee36817)
- changelog entry for v0.3.0 OAuth migration (748194e)

### Tests
- regression guard for cloud-server config pipeline (#15) (adc8f1f)

### Build / CI
- wire downstream SKILL.md trigger validation (backlog 1) (#18) (d008348)
- wire Mcp.FleetLint cross-repo consistency gate (Sprint 2) (#14) (4fda249)
- wire Mcp.LinkCheck markdown link integrity gate (#13) (59e6a7f)
- prune old GHCR versions after build (keep 5) (efa88b1)
- bump actions/checkout to v5 for Node.js 24 (81952a9)
- add reusable VPS deploy (deploy.yml + forced-command deploy.sh) (f3f1f3c)
- build cloud image inside the xrpl-cloud release (4550737)
- convert docker.yml to shared reusable build-push caller (36fce13)
- switch docs-i18n gate to shared Mcp.I18nCheck tool (c158120)
- wire shared Mcp.ToolsDoc — config + manifest + docs-codegen gate + TOOLS.generated.md (131 tools: xrpl + xrpl-signer) (c23377c)
- unify layout (docs/*.ru.md→docs/ru/) + bilingual plugin READMEs + unified gate (e598eca)

### Other
- release: xrpl-local v0.3.7 (c5fcb2b)
- release: xrpl-cloud v0.3.1 (d535155)
- deps: bump Mcp.Auth.ResourceServer 0.2.0 → 0.3.0 + Mcp.FleetLint 0.1.0 → 0.2.0 (#19) (4b972d9)
- chore(tools): bump mcp.toolsdoc 0.1.0 -> 0.1.1 (Windows EOL fix) (#10) (20f65af)
- release: xrpl-local v0.3.6 (0ecb6a5)
- Merge feat/oauth-resource-server: OAuth 2.1 for xrpl cloud server + plugin 0.3.0 (32efdf5)
- docs+release: xrpl-cloud OAuth migration docs + version 0.3.0 (fee5574)

## v0.3.5 — 2026-05-27

### Features
- structured error envelopes via XrplErrorClassifier + McpException (97692e8)

## v0.3.4 — 2026-05-27

### Fixes
- graceful errors on invalid XRPL addresses (d682b63)

## v0.3.3 — 2026-05-27

### Build / CI
- bump actions/attest-build-provenance from 2 to 4 (#6) (d34494e)
- bump docker/login-action from 3 to 4 (#5) (3fa0098)
- bump actions/setup-dotnet from 4 to 5 (#4) (aa67ba7)
- bump docker/build-push-action from 6 to 7 (#3) (572ed84)

### Other
- deps: Bump the dotnet-minor-patch group with 2 updates (#7) (cc08c0f)

## v0.3.2 — 2026-05-27

### Fixes
- production polish — stale VPS paths, hardcoded IP, script output (87593ab)

## v0.3.1 — 2026-05-27

### Documentation
- post-release fixes — plugin update syntax, stale marketplace name (4e1b768)

## v0.3.0 — 2026-05-27

### Features
- payment credentialIdsJson + xrpl_hash_credential (62bc29c)
- add 50 prepare/read tools for 12 XRPL amendments (2ee21e2)

### Documentation
- bilingual EN/RU convention + 12 Cowork recipes + schema regen (0f25e5d)

### Tests
- unit + integration smoke for 50 new MCP tools (603aa77)

### Build / CI
- mark CodeQL upload continue-on-error (GHAS unavailable on free private) (4a13cc9)
- Dependabot + CodeQL + branch-protection docs (c530621)

### Other
- release: xrpl-cloud v0.1.1 (b6aecf8)
- release: xrpl-local v0.2.0 (794053b)

## v0.2.0 — 2026-05-26

### Features
- audit log — JSONL append-only file backend (b153002)
- HD wallets (BIP-44, encrypted mnemonic) (f22a66b)
- §5 OpenTelemetry metrics + Prometheus + pool TTL (4ef56bb)
- close §1/§2 tail tools — manifest, escrows, signer status, XLS-70, AccountDelete preflight (59a9d91)
- rate-limit per token, CORS, request logging + Server.Tests (+57 tests) (8b76ea0)
- add tx_explain / tx_preflight / tx_simulate + fee escalation (9636ea3)
- add Path / Gateway / ServerState / Subscribe tools (1c0e7bc)
- add typed prepare wrappers for Account/NFT/Escrow/Check/PayChan/AMM/Issuer (835a544)

### Refactoring
- §6 code quality cleanup (eba642e)

### Documentation
- rewrite features.md from roadmap to feature catalogue (2a3a67f)
- §8 glossary, per-OS troubleshooting, Cowork example (7308bea)
- §7 supply chain — features.md tick + supply-chain.md guide (381f3b4)
- mark §5 server-infra (5 of 8) as complete (dc0aeda)
- mark §3 UX prepare-flow as complete (e1c0d42)
- update features §2 with implementation status (0766ef8)
- add features.md roadmap (e967590)
- switch paths to /opt/staticbit-xrpl-mcp + new repo URL (9487f33)

### Tests
- new integration-tests project + daily CI workflow (8af9b2e)
- cover explain/decode/preflight/options (+39 unit tests) (fd4fd53)
- cover Path / Gateway / Subscription tools (+26 unit tests) (afb37a6)
- cover typed prepare wrappers (+57 unit tests) (cf18fc8)

### Build / CI
- SchemaGen + docs/tools-schema.json (74 tools) (0db37f0)
- §7 supply-chain pipeline — SBOM, SLSA, signing, deterministic (d7700ef)

### Build / CI
- mark SLSA attestation step continue-on-error (free-plan limit) (fdfb529)
- mark shell scripts executable in git (mode 755) (8345e55)
- normalize line endings — fix release-plugin pre-flight on Linux (5224168)

### Other
- chore: import StaticBitXrplMcp + xrpl-{cloud,local,signer} plugins (c631919)

# xrpl-signer changelog

All notable changes to this plugin are listed here. Newest at the top.

## v0.1.1 — 2026-05-25

### Source-repo changes (StaticBitXrplMcp)
- build(release): add release-plugin.sh orchestrator + RELEASE.md guide (1de9501)
- build: enable single-file compression for all RIDs (edd60de)
- feat: offline stdio signer + cross-platform binaries build (28fd54d)
- fix(alerts): drop scanner noise — 404 without alert for non-/mcp paths (45e267c)
- feat(alerts): admin Telegram alerts mirror of TelegramMCP (cf9b8e9)
- docs(deploy): add explicit ENV var setup for bearer + project-scope .mcp.json (752e29b)
- chore: include .env.xrpl-mcp.example in repo (whitelist in .gitignore) (44163d5)
- feat: bearer auth, rate limit, Traefik-platform compose (7dda029)
- feat: dockerize server with multi-arch ghcr publishing (16d5a08)
- docs: update README with release publish workflow and tool catalog (f32a911)
- feat: add prepare/submit two-phase write flow with 9 new tools (a0af00e)
- feat: add 11 read-only XRPL MCP tools (f170098)
- chore: initial commit (4329a82)

### Marketplace-repo changes (manifests, skills, docs)
- refactor: split xrpl plugin into three modular plugins (3d46e16)

