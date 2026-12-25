# Contributing Guidelines

Please remember to follow these contributing guidelines when committing or submitting a pull request to this
repository.

> [!NOTE]
> Pull requests are not enabled while Constellation is in public preview and active development continues. These
> guidelines will apply once they are enabled.

## Commit Message Guidelines

Each commit message consists of a **header**, a **body**, and a **footer**. The header has a special format that
includes a **type**, a **scope**, and a **subject**:

```
<type>(<scope>): <subject>
<BLANK LINE>
<body>
<BLANK LINE>
<footer>
```

The **header** is mandatory and the **scope** of the header is optional.

Example - `fix: remove unused dependency Serilog.Sinks.Debug`

Any line of the commit message cannot be longer than 100 characters. This allows the message to be easier to read on
GitHub as well as in various Git tools.

#### Type

Must be one of the following:

* **chore**: Changes to the build process or auxiliary tools and libraries such as documentation generation, or changes
  to project configuration files.
* **deps**: Changes to dependencies.
* **docs**: Documentation only changes.
* **feat**: A new feature.
* **fix**: A bug fix or hotfix.
* **merge**: Used when merging a feature or fix branch into the main branch
  (see [Pull Request Guidelines](#pull-request-guidelines)).
* **perf**: A code change that improves performance.
* **refactor**: A code change that neither fixes a bug nor adds a feature.
* **style**: Changes that do not affect the meaning of the code (white-space, formatting, missing semicolons, etc.).
* **test**: Adding missing tests.

#### Scope

The scope is optional and should reference the issue ID (e.g., 43) when applicable. Other scopes could specify the
place of the commit change, for example `nsis`, `mac`, `linux`, etc.

#### Subject

The subject contains a succinct description of the change:

* use the imperative, present tense: `change` not `changed` nor `changes`,
* don't capitalize the first letter,
* no dot (.) at the end.

#### Body

Just as in the **subject**, use the imperative, present tense: "change" not "changed" nor "changes."
The body should include the motivation for the change and contrast this with previous behavior.

#### Footer

The footer should contain any information about **Breaking Changes** and reference any related issues or tasks if
not mentioned in the scope.

**Breaking Changes** should start with the word `BREAKING CHANGE:` with a space or two newlines. The rest of the commit
message is then used for this.

## Pull Request Guidelines

Once pull requests are enabled, they are the best way to propose changes to the Constellation codebase.

#### Forking

We require that all changes be made in a feature-branch and not in the main branch of a forked repository. This makes it
easier to submit multiple pull requests without confusion and allows us to quickly glance at the branch name to get an
idea of what is being changed.

#### Branching

Branches should be prefixed with the type of change being made and issue ID (automatically determined by GitHub),
followed by a short description of the change. For example, a branch for a new feature adding support for the
notification endpoint should be named as `feature/43/data-aggregator-refactor`.

Pull requests should be opened against the work branch for the version the change applies to. The correct work branch
to target is typically indicated by the current active version milestone. If one does not exist, the change should be
targeted at the work branch for the next release.

Branches targeting a future release (work branches) must use the style `work/YYYY.M.V` where:

* `YYYY` = year (e.g., 2025)
* `M` = month (numeric, e.g., 12)
* `V` = version (patch number, e.g., 1)

Example: `work/2025.12.1`

#### Committing

Please follow the **Commit Message Guidelines** above when writing commit messages.

* Commits should target the appropriate work branch for the release being worked on. The work branch to target is
  indicated by the current active version milestone.
* Preserve commits on your feature/work branches during development and review. However, when the work branch is merged
  into `master` for a new release, the merge will be performed as a squash commit.
    * The squash merge into `master` will use the `merge` type in the commit message. For example:
      `merge: branch 'work/2025.12.1' into branch 'master'`
    * Ensure the resulting squash commit message follows the Commit Message Guidelines and is edited if needed.
* Including an issue ID in the scope is strongly recommended for consistency and traceability.

#### Force Pushing

Force pushing to your own feature branch is allowed but should be avoided if possible. Acceptable instances of force
pushing include squashing commits prior to an internal review or rebasing to incorporate upstream changes before a
merge.
