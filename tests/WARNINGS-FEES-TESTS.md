# Warnings and fees: what is tested and how to run it

The tests talk to a running API. They never run against production: start the API on a
copy of the workbook, then run the script against it.

## Run it

Start the API on a copy of the workbook, never on the production file:

```
cp <workbook copy>.xlsx /tmp/copy.xlsx
export PATH=$HOME/dotnet:$PATH
Excel__Path=/tmp/copy.xlsx ASPNETCORE_URLS=http://127.0.0.1:5199 \
  dotnet run --project oust-university-system/backend/src/Oust.Api -c Release
```

Then, in a second terminal, run all three suites:

```
python3 tests/warnings_fees_api.py http://127.0.0.1:5199
python3 tests/security_api.py      http://127.0.0.1:5199
python3 tests/render_widths.py     http://127.0.0.1:5199
```

Each prints PASS or FAIL per check and a count on the last line, and exits non-zero if
anything fails. `render_widths.py` needs google-chrome on PATH and renders the screens at
390 and 1400 wide.

Counts as of 14 December 2026: warnings and fees 38/38, security 27/27 plus one skipped
check that belongs to the single-session branch, layout 12/12.

## What it covers

Fees, admin side
- The list returns the whole student body, not a slice: page 1 holds 50 rows and the last page is reachable.
- Every student starts as Paid.
- Search by student code finds exactly that student.

Fees, paid and unpaid
- Marking a student Unpaid sets the status the student sees.
- Marking the same student Unpaid twice leaves one notice, not two.
- Marking the student Paid again clears the open unpaid notice.

Warnings, who may issue one
- Doctor: allowed on a course he lectures, 403 on a course he does not.
- Teaching assistant: allowed on a course he has a section on, 403 on a foreign course.
- Admin: allowed on any course.
- Student: 403.
- Unknown course code and unknown student id: 400.

Warnings, student side
- The student sees his own warnings.
- Opening the screen marks them as seen, and the admin list shows the seen flag set.

Role walls
- Student, doctor and teaching assistant are each blocked from the admin fees list, from changing a fee status, and from the admin warning list.
- The four endpoints reject a request with no token.

## Not covered yet

- The screens themselves (the frontend has none of this yet).
- Login hardening, lockout and the rest of the security pass.
- Reading another student's data by changing ids in the request; that belongs to the security pass.

## Pointing the frontend at a local API

The frontend reads its API address from the browser, not from a file, so nothing in the repo
has to change. Open the app, then in the browser console on the same page:

```js
localStorage.setItem('oust.config', JSON.stringify({ base: 'http://127.0.0.1:5199', mode: 'api' }));
localStorage.removeItem('oust.token');
location.reload();
```

That points the app at the local API. To go back to the deployed one, remove the key and reload:

```js
localStorage.removeItem('oust.config');
location.reload();
```

If the API is on a different port, change the URL in the first line. The local API must be
started with the frontend's origin allowed, which it is by default when no CORS origins are
configured.

## Restart check

The workbook is written by a background service every 10 seconds. After the last write,
wait about 15 seconds, stop the API, start it again on the same file, and read the state back.

Result on 14 December 2026, local copy of the production workbook: a warning (MTH101,
WeakResults, note "persist-test") and a fee status of Unpaid with its two notices were all
present after the restart, with nothing duplicated.

## Hard kill

A write is flushed about a second after it is made, and a graceful stop flushes anything left,
so a hard kill can only lose the last moment of writes.

Result on 14 December 2026: a warning was written, the process was killed with SIGKILL three
seconds later without any shutdown, and the warning was still there after starting the API again.
