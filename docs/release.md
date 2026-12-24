# Release a version

Publishing a GitHub release builds the images and pushes them to Docker Hub:

| Image | Content |
| --- | --- |
| `fboucher/pige-mot` | The app |
| `fboucher/pige-mot-dab` | Data API Builder with its configuration |
| `fboucher/pige-mot-migrate` | Database scripts |
| `fboucher/pige-mot-backup` | Scheduled backups and restore |

## Once

In the repository settings, under **Secrets and variables > Actions**, add:

- `DOCKER_USERNAME`: the Docker Hub account
- `DOCKER_PASSWORD`: an [access token](https://docs.docker.com/security/access-tokens/) of that account, with read and write access

## Each release

1. Set the new number in `Directory.Build.props`, `.env.example` and [deploy.md](deploy.md), and merge it to `main`.
2. Create a release on GitHub from `main`, with the same number as its tag: `v0.1.0` for `0.1.0`.

The workflow stops before it publishes anything when the tag and `Directory.Build.props` differ, or when a test fails. A release gets the tags `0.1.0`, `0.1` and `latest`. A pre-release, such as `v0.2.0-beta.1`, only gets its own number.

To try again after a failure, use **Re-run jobs** on the failed run.
