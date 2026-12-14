# Warnings and fees: what is tested and how to run it

The tests talk to a running API. They never run against production: start the API on a
copy of the workbook, then run the script against it.

## Run it

```
cp <workbook copy>.xlsx /tmp/copy.xlsx
export PATH=$HOME/dotnet:$PATH
Excel__Path=/tmp/copy.xlsx ASPNETCORE_URLS=http://127.0.0.1:5199 \
  dotnet run --project oust-university-system/backend/src/Oust.Api -c Release

# in a second terminal
python3 tests/warnings_fees_api.py http://127.0.0.1:5199
```

Every line prints PASS or FAIL, and the last line is the count. The script exits non-zero
if anything fails, so it can go in CI as is.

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

## Restart check

The workbook is written by a background service every 10 seconds. After the last write,
wait about 15 seconds, stop the API, start it again on the same file, and read the state back.

Result on 14 December 2026, local copy of the production workbook: a warning (MTH101,
WeakResults, note "persist-test") and a fee status of Unpaid with its two notices were all
present after the restart, with nothing duplicated.
