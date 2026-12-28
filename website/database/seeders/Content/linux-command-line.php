<?php

use Database\Seeders\Content\Q;

/**
 * DRAFT CONTENT pending review by a qualified person (see config zeroday.content_reviewed).
 * All examples are fictional. The commands taught in guided exercises are the ones the ZERO//DAY simulated terminal supports:
 * pwd, ls (-a -l), cd, cat (-n), head/tail (-n), grep (-i -v -c -n), wc (-l -w -c), sort (-r -n -u), uniq (-c), cut (-d -f), echo, id, whoami, ps,
 * pipes and the > and >> redirections. mkdir, cp, mv, rm, find, chmod, chown and sudo are taught as concepts only.
 */
$sample = <<<'LOG'
```
09:01 OK     alice  10.0.0.5
09:02 FAILED bob    203.0.113.9
09:03 FAILED bob    203.0.113.9
09:04 OK     alice  10.0.0.5
09:05 FAILED carol  198.51.100.7
```
LOG;

return [
    'course' => [
        'key' => 'linux-command-line', 'title' => 'Linux and Command Line', 'difficulty' => 'beginner',
        'description' => 'Learn to work at a command line the way security analysts do: navigate, read, search and filter text, combine commands and understand permissions. Draft content, pending review.',
        'skills' => ['Navigating a file system', 'Searching and filtering text', 'Permissions', 'Pipes and redirection'],
    ],
    'modules' => [
        [
            'key' => 'first-terminal', 'title' => 'Your first terminal', 'summary' => 'What a shell is and how to find your way around.',
            'lessons' => [
                ['key' => 'lnx-what-is-a-shell', 'title' => 'What is a shell and why analysts use it', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
A **terminal** is a window where you type text commands. The **shell** is the program inside it that reads what you type and runs it. On Linux the usual shell is Bash.

Security analysts use the command line because:

- **Logs are text**, and the shell is excellent at searching and counting text quickly.
- Commands can be **combined** to answer a question in one line.
- Work is **repeatable**: you can write down the exact commands you ran.
- Servers often have **no graphical interface** at all.

## Anatomy of a command
```
ls -l /var/log
```
- `ls` is the **command**.
- `-l` is an **option** that changes how it behaves.
- `/var/log` is an **argument**: the thing to act on.

In ZERO//DAY the terminal is a **simulation** with fictional files. Nothing you type there runs on your own computer.
MD],
                ['key' => 'lnx-where-am-i', 'title' => 'Where am I? pwd, ls and cd', 'kind' => 'guided_exercise', 'minutes' => 15, 'body' => <<<'MD'
Three commands let you find your way around.

- `pwd` prints your **present working directory**.
- `ls` lists what is in a directory.
- `cd` changes directory.

## Example session (fictional NEXUS workstation)
```
$ pwd
/home/trainee
$ ls
briefing.txt  logs  notes
$ cd logs
$ pwd
/home/trainee/logs
$ ls
auth.log  system.log
$ cd ..
$ pwd
/home/trainee
```

## Try it yourself
In the ZERO//DAY game terminal, or by following the transcript above:

1. Print where you are.
2. List the directory.
3. Move into `logs` and list it.
4. Move back up with `cd ..`.

**Tip:** `cd` with no argument usually returns you to your home directory, and `cd -` returns to the previous directory on a real Linux system. If a command does not behave as you expect in the simulation, use `help` to see what it supports.
MD],
                ['key' => 'lnx-getting-help', 'title' => 'Getting help: help, hint and usage text', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
Nobody remembers every option. Good analysts know how to **find out**.

In the ZERO//DAY terminal:

- `help` lists the commands available.
- `help <command>` (for example `help grep`) shows its usage and options.
- `hint` gives a nudge when you are stuck in a mission.

## Reading a usage line
```
grep [-i] [-v] [-c] [-n] pattern [file...]
```
Square brackets `[ ]` mean **optional**. So `grep` needs a `pattern`, may take any of the listed options, and may take one or more files.

## Exercise
Use `help` to answer: which option of `head` controls how many lines are shown? (Check `help head` and write the option down.)

## Answer
`-n`, as in `head -n 5 file`.

On a real Linux system the manual is read with `man <command>` and many commands accept `--help`. Those are concept-only here; the simulation uses `help`.
MD],
                ['key' => 'lnx-absolute-and-relative-paths', 'title' => 'Absolute and relative paths', 'kind' => 'reading', 'minutes' => 8, 'body' => <<<'MD'
A **path** says where a file or directory is.

- An **absolute path** starts at the root, `/`, and works from anywhere: `/home/trainee/logs/auth.log`.
- A **relative path** starts from where you are now: `logs/auth.log` when you are in `/home/trainee`.

## Useful shortcuts
| Symbol | Meaning |
|---|---|
| `/` | The root of the file system |
| `~` | Your home directory (on a real system) |
| `.` | The current directory |
| `..` | The parent directory |

## Example
From `/home/trainee/logs`:
- `cat auth.log` reads the file in the current directory.
- `cat ../notes` reads `notes` in the parent directory.
- `cat /home/trainee/notes` reads the same file using the absolute path.

When in doubt, use `pwd` first, then choose.
MD],
                ['key' => 'lnx-check-first-terminal', 'title' => 'Module check: Your first terminal', 'kind' => 'knowledge_check', 'minutes' => 7, 'check' => [
                    Q::s('Which command prints your current directory?', ['pwd', 'ls', 'cd', 'whoami'], 0),
                    Q::s('What does cd .. do?', ['Moves up one directory', 'Lists hidden files', 'Deletes the directory', 'Shows the manual'], 0),
                    Q::t('A path that starts with / is an absolute path.', true),
                    Q::s('Which command lists the files in the current directory?', ['ls', 'pwd', 'cat', 'id'], 0),
                    Q::s('In the command ls -l /var/log, what is -l?', ['An option', 'An argument', 'The command', 'A path'], 0),
                ]],
            ],
        ],
        [
            'key' => 'reading-files', 'title' => 'Reading files', 'summary' => 'Viewing files, hidden files, details and wildcards.',
            'lessons' => [
                ['key' => 'lnx-cat-head-tail', 'title' => 'cat, head and tail', 'kind' => 'guided_exercise', 'minutes' => 15, 'body' => <<<'MD'
Three commands show file contents.

- `cat file` prints the **whole** file. `cat -n file` adds line numbers.
- `head -n 3 file` prints the **first** 3 lines.
- `tail -n 3 file` prints the **last** 3 lines. Analysts use it a lot, because the newest log entries are at the end.

## Example (fictional `auth.log`)
```
$ cat -n auth.log
1  09:01 OK     alice  10.0.0.5
2  09:02 FAILED bob    203.0.113.9
3  09:03 FAILED bob    203.0.113.9
4  09:04 OK     alice  10.0.0.5
5  09:05 FAILED carol  198.51.100.7
$ head -n 2 auth.log
09:01 OK     alice  10.0.0.5
09:02 FAILED bob    203.0.113.9
$ tail -n 1 auth.log
09:05 FAILED carol  198.51.100.7
```

## Exercise
What would `tail -n 2 auth.log` print? **Answer:** the last two lines, the `alice` line at 09:04 and the `carol` line at 09:05.
MD],
                ['key' => 'lnx-hidden-files-and-details', 'title' => 'Hidden files and details with ls -a and ls -l', 'kind' => 'guided_exercise', 'minutes' => 12, 'body' => <<<'MD'
- `ls -a` shows **hidden** entries. On Linux, names starting with a dot, such as `.bash_history`, are hidden by default.
- `ls -l` shows a **long listing** with permissions, owner, size and time.
- Options combine: `ls -la`.

## Reading a long listing
```
-rw-r--r-- 1 trainee staff 1482 Mar  2 09:15 auth.log
drwxr-xr-x 2 trainee staff 4096 Mar  1 17:30 notes
```
From left to right: **type and permissions**, link count, **owner**, **group**, **size** in bytes, **modified time**, **name**. A leading `d` marks a directory and `-` a regular file.

## Why analysts care
Hidden files can hold history and configuration. File times help you build a timeline. Unexpected owners or permissions can be a sign that something changed.

## Exercise
In the listing above, who owns `auth.log`, and is it a directory? **Answer:** the owner is `trainee`, and it is a regular file (the line starts with `-`).
MD],
                ['key' => 'lnx-wildcards', 'title' => 'Wildcards', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
**Wildcards** let one pattern match many file names. The shell expands them before the command runs.

- `*` matches any number of characters.
- `?` matches exactly one character.

## Examples
```
$ ls
auth.log  auth.log.1  system.log  notes.txt
$ ls *.log
auth.log  system.log
$ ls auth.log.?
auth.log.1
$ grep -c FAILED *.log
auth.log:3
system.log:0
```

## Exercise
Given the files above, which files does `ls *.txt` list? **Answer:** only `notes.txt`.

## Caution
A wildcard in a command that **changes** things, such as deleting files, can affect many files at once. Always list first with `ls` using the same pattern.
MD],
                ['key' => 'lnx-creating-copying-deleting', 'title' => 'Concept: creating, copying, moving and deleting files', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
This lesson is **concept only**: these commands are not available in the ZERO//DAY simulation, but you will meet them on real systems.

| Command | What it does |
|---|---|
| `mkdir name` | Creates a directory |
| `touch file` | Creates an empty file, or updates its modified time |
| `cp from to` | Copies a file |
| `mv from to` | Moves or renames a file |
| `rm file` | Removes a file |

## Why `rm` deserves respect
On most Linux systems there is **no recycle bin**. A deleted file is usually gone. Wildcards and mistakes make this worse, for example a stray space in a path.

## Habits that protect you
- Run `ls` with the same pattern **before** you delete.
- Work on **copies** of evidence, never the original.
- On a real system, only run commands you understand, on machines you are **authorised** to use.
MD],
                ['key' => 'lnx-check-reading-files', 'title' => 'Module check: Reading files', 'kind' => 'knowledge_check', 'minutes' => 8, 'check' => [
                    Q::s('Which command shows the whole content of a small file?', ['cat', 'ls', 'cd', 'pwd'], 0),
                    Q::s('Which command shows only the last lines of a file?', ['tail', 'head', 'cat', 'wc'], 0),
                    Q::s('What does ls -a add to the listing?', ['Hidden files whose names start with a dot', 'File sizes only', 'Sorting by size', 'Deleted files'], 0),
                    Q::s('What does *.log match?', ['Every name ending in .log', 'Only a file named star.log', 'Only directories', 'Only hidden files'], 0),
                    Q::t('On most real Linux systems, a file removed with rm usually cannot be recovered from a recycle bin.', true),
                ]],
            ],
        ],
        [
            'key' => 'searching-and-filtering', 'title' => 'Searching and filtering text', 'summary' => 'grep, counting, sorting and picking columns.',
            'lessons' => [
                ['key' => 'lnx-grep-basics', 'title' => 'grep basics', 'kind' => 'guided_exercise', 'minutes' => 15, 'body' => <<<MD
`grep` prints the lines of a file that contain a **pattern**.

```
grep FAILED auth.log
```

Using this fictional `auth.log`:

$sample

```
\$ grep FAILED auth.log
09:02 FAILED bob    203.0.113.9
09:03 FAILED bob    203.0.113.9
09:05 FAILED carol  198.51.100.7
\$ grep bob auth.log
09:02 FAILED bob    203.0.113.9
09:03 FAILED bob    203.0.113.9
```

## Exercise
What does `grep alice auth.log` print? **Answer:** the two `OK` lines for `alice` (09:01 and 09:04).

Patterns are case-sensitive by default, so `grep failed auth.log` prints nothing. The next lesson shows the option that fixes that.
MD],
                ['key' => 'lnx-grep-options', 'title' => 'grep options: ignore case, count, invert, line numbers', 'kind' => 'guided_exercise', 'minutes' => 12, 'body' => <<<MD
Options change how `grep` behaves.

| Option | Meaning |
|---|---|
| `-i` | Ignore upper/lower case |
| `-c` | Print only the **count** of matching lines |
| `-v` | Invert: print lines that do **not** match |
| `-n` | Show line numbers |

With the same `auth.log`:

$sample

```
\$ grep -i failed auth.log | head -n 1
09:02 FAILED bob    203.0.113.9
\$ grep -c FAILED auth.log
3
\$ grep -v FAILED auth.log
09:01 OK     alice  10.0.0.5
09:04 OK     alice  10.0.0.5
\$ grep -n carol auth.log
5:09:05 FAILED carol  198.51.100.7
```

## Exercise
What does `grep -c OK auth.log` print? **Answer:** `2`.
MD],
                ['key' => 'lnx-wc-sort-uniq', 'title' => 'Counting and sorting: wc, sort and uniq', 'kind' => 'guided_exercise', 'minutes' => 15, 'body' => <<<'MD'
- `wc -l file` counts **lines** (`-w` words, `-c` characters).
- `sort file` sorts lines alphabetically. Add `-r` to reverse, `-n` for numbers, `-u` to drop duplicates.
- `uniq` collapses **adjacent** repeated lines. `uniq -c` also counts them.

Because `uniq` only sees **adjacent** duplicates, you almost always **sort first**:

```
$ sort names.txt | uniq -c
      2 alice
      2 bob
      1 carol
```

## Why this matters
"Which values appear most often?" is one of the most common analyst questions: which address failed most, which user appears most, which error repeats. `sort | uniq -c | sort -rn` answers it, and you will build it in the pipes module.

## Exercise
Why does `uniq` on an unsorted file miss duplicates? **Answer:** it only compares each line with the one right before it, so identical lines that are not next to each other are not merged.
MD],
                ['key' => 'lnx-cut-columns', 'title' => 'Picking columns with cut', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
`cut` extracts fields from each line.

```
cut -d' ' -f3 file
```
- `-d` sets the **delimiter** that separates fields (here a space).
- `-f` chooses which **field numbers** to keep.

Using a comma-separated example:

```
$ cat logins.csv
alice,10.0.0.5,OK
bob,203.0.113.9,FAILED
$ cut -d, -f1 logins.csv
alice
bob
$ cut -d, -f1,3 logins.csv
alice,OK
bob,FAILED
```

## Tip
Count the fields first. If a log pads columns with several spaces, the "fields" may not be where you expect; look at a few lines before you rely on the numbers.

## Exercise
Which command prints only the IP addresses from `logins.csv`? **Answer:** `cut -d, -f2 logins.csv`.
MD],
                ['key' => 'lnx-concept-find', 'title' => 'Concept: finding files with find', 'kind' => 'reading', 'minutes' => 8, 'body' => <<<'MD'
This lesson is **concept only**: `find` is not available in the ZERO//DAY simulation.

`grep` searches **inside** files for text. `find` searches for **files** by name, type, size or time.

Examples on a real system:
```
find /var/log -name "*.log"
find /home -type f -mtime -1
```
The first looks for files ending in `.log`. The second looks for regular files modified in the last day.

## Why analysts use it
- To locate where an application writes its logs.
- To find files changed during an incident window, which helps build a timeline.

Remember that you must be **authorised** to search a system, and that searching large file systems can be slow.
MD],
                ['key' => 'lnx-check-searching', 'title' => 'Module check: Searching and filtering text', 'kind' => 'knowledge_check', 'minutes' => 10, 'check' => [
                    Q::s('Which command prints the lines of auth.log that contain FAILED?', ['grep FAILED auth.log', 'cat FAILED auth.log', 'wc FAILED auth.log', 'head FAILED auth.log'], 0),
                    Q::s('What does grep -c FAILED auth.log print?', ['The number of matching lines', 'The matching lines in colour', 'The file size', 'Only the first match'], 0),
                    Q::s('grep -v FAILED shows lines that...', ['Do not contain FAILED', 'Contain FAILED', 'Start with FAILED', 'Are empty'], 0),
                    Q::s('Why is sort usually used before uniq -c?', ['uniq only merges identical lines that are next to each other', 'sort encrypts the output', 'uniq cannot read files', 'sort deletes duplicates by itself'], 0),
                    Q::s('What does cut -d\' \' -f3 select?', ['The third space-separated field of each line', 'The third line', 'The third character', 'The third file'], 0),
                    Q::s('What does wc -l auth.log print?', ['The number of lines in the file', 'The number of words only', 'The file\'s owner', 'The last line'], 0),
                ]],
            ],
        ],
        [
            'key' => 'pipes-and-redirection', 'title' => 'Pipes and redirection', 'summary' => 'Combine commands and save results.',
            'lessons' => [
                ['key' => 'lnx-what-a-pipe-does', 'title' => 'What a pipe does', 'kind' => 'reading', 'minutes' => 8, 'body' => <<<'MD'
The **pipe**, written `|`, connects the **output** of one command to the **input** of the next.

```
grep FAILED auth.log | wc -l
```
1. `grep FAILED auth.log` prints the failed lines.
2. The pipe passes them to `wc -l`.
3. `wc -l` counts them and prints a number.

Each command does one small job, and the pipe joins them. That is the core idea of working at the command line: **small tools, combined**.

## Reading a pipeline
Read it **left to right** and ask at each `|`: what does the data look like now? If you can describe the output of every stage, you understand the pipeline.
MD],
                ['key' => 'lnx-building-pipelines', 'title' => 'Building pipelines step by step', 'kind' => 'guided_exercise', 'minutes' => 20, 'body' => <<<MD
Build pipelines **one stage at a time**, checking the output as you go.

**Question:** which user had the most failed logins in this fictional log?

$sample

```
\$ grep FAILED auth.log
09:02 FAILED bob    203.0.113.9
09:03 FAILED bob    203.0.113.9
09:05 FAILED carol  198.51.100.7
\$ grep FAILED auth.log | cut -d' ' -f3
```

Because the log pads columns with several spaces, the field numbers may differ from what you expect. **Look at the output** and adjust, rather than assuming. Once you have the user names in a column:

```
\$ grep FAILED auth.log | cut -d' ' -f3 | sort | uniq -c | sort -rn
      2 bob
      1 carol
```

## Exercise
Explain what each stage does. **Answer:** `grep` keeps failed lines, `cut` keeps the user field, `sort` groups identical names together, `uniq -c` counts each name, and `sort -rn` puts the biggest count first.
MD],
                ['key' => 'lnx-saving-output', 'title' => 'Saving output with > and >>', 'kind' => 'guided_exercise', 'minutes' => 12, 'body' => <<<'MD'
**Redirection** sends output to a file instead of the screen.

- `>` writes to a file and **replaces** anything already there.
- `>>` **appends** to the end of the file.

```
$ grep FAILED auth.log > failed.txt
$ wc -l failed.txt
3 failed.txt
$ echo "Checked by trainee" >> failed.txt
$ tail -n 1 failed.txt
Checked by trainee
```

## Why it matters
Saving results gives you **evidence** and notes you can attach to a report. But `>` is destructive: pointing it at the wrong existing file overwrites it silently. If in doubt, choose a new file name or use `>>`.

## Exercise
You run `echo "first" > notes.txt` and later `echo "second" > notes.txt`. What does `notes.txt` contain? **Answer:** only `second`, because `>` replaced the earlier content. With `>>` it would contain both lines.
MD],
                ['key' => 'lnx-debugging-a-pipeline', 'title' => 'Debugging a pipeline', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
A pipeline gives the wrong answer. Do not guess; **isolate the stage**.

## Fictional problem
Goal: count distinct failed users. Someone wrote:
```
grep FAILED auth.log | cut -d' ' -f3 | uniq -c
```
and got counts of 1 for names that clearly repeat.

## Method
1. Run just `grep FAILED auth.log`. Is the data what you expect?
2. Add `| cut -d' ' -f3`. Are the names where you expect, and are some lines empty?
3. Add `| sort`. Now identical names sit together.
4. Add `| uniq -c`.

## Diagnosis
`uniq` was run on **unsorted** names, so repeated names that were not adjacent were not merged. Adding `sort` before `uniq -c` fixes it.

## Habit
When output surprises you, **shorten** the pipeline until it makes sense, then rebuild it one stage at a time.
MD],
                ['key' => 'lnx-check-pipes', 'title' => 'Module check: Pipes and redirection', 'kind' => 'knowledge_check', 'minutes' => 10, 'check' => [
                    Q::s('What does the pipe symbol | do?', ['Sends one command\'s output into the next command', 'Saves output to a file', 'Deletes output', 'Runs the command on another computer'], 0),
                    Q::s('Which symbol appends output to a file instead of replacing it?', ['>>', '>', '|', '&'], 0),
                    Q::s('What does grep FAILED auth.log | wc -l print?', ['The number of lines containing FAILED', 'The file size', 'The names of the failed users', 'Nothing'], 0),
                    Q::t('Using > on an existing file replaces its contents.', true),
                    Q::s('A pipeline gives unexpected output. What is a good first step?', ['Run it one stage at a time to see where the output changes', 'Delete the file', 'Retype the same command repeatedly', 'Switch computers'], 0),
                    Q::s('Which pipeline prints the lines containing root, sorted?', ['grep root auth.log | sort', 'sort | grep root auth.log', 'grep | root sort auth.log', 'root | grep | sort auth.log'], 0),
                ]],
            ],
        ],
        [
            'key' => 'users-permissions-processes', 'title' => 'Users, permissions and processes', 'summary' => 'Who you are, what you may do, and what is running.',
            'lessons' => [
                ['key' => 'lnx-users-and-groups', 'title' => 'Users and groups: whoami and id', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
Every action on Linux is done by a **user**, and users belong to **groups**.

- `whoami` prints your user name.
- `id` prints your user number and groups.

```
$ whoami
trainee
$ id
uid=1001(trainee) gid=1001(trainee) groups=1001(trainee),100(staff)
```

## Why it matters
Permissions are decided by **who you are**. When something looks wrong on a system, one of the first questions is: **which account** did this? The same question applies in logs: the user field tells you whose permissions were used.

## Exercise
In the output above, which groups does `trainee` belong to? **Answer:** `trainee` and `staff`.
MD],
                ['key' => 'lnx-reading-permissions', 'title' => 'Reading permissions in ls -l', 'kind' => 'guided_exercise', 'minutes' => 15, 'body' => <<<'MD'
The first column of `ls -l` is ten characters.

```
-rwxr-x--- 1 trainee staff 820 Mar 2 09:15 report.sh
```

| Characters | Meaning |
|---|---|
| `-` | File type (`-` file, `d` directory) |
| `rwx` | **Owner** can read, write, execute |
| `r-x` | **Group** can read and execute, not write |
| `---` | **Everyone else** has no access |

`r` is read, `w` is write, `x` is execute (run, or enter a directory). A dash means that permission is not given.

## Exercise
For `-rw-r--r--`, who can change the file? **Answer:** only the owner (`rw-`). The group and others can read (`r--`) but not write.

## Security angle
A sensitive file that **everyone** can read, or a system file that anyone can write, is a finding. Checking permissions is part of reviewing a system.
MD],
                ['key' => 'lnx-concept-permissions-and-elevation', 'title' => 'Concept: changing permissions and elevation', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
This lesson is **concept only**: these commands are not available in the simulation.

- `chmod` **changes** a file's permissions, for example `chmod 640 file` or `chmod u+x script`.
- `chown` **changes the owner** of a file.
- `sudo` runs one command with the privileges of an administrator (root), if you are allowed to.

## The principle: least privilege
Give files only the permissions they need. A configuration file that the web server must read should not be writable by everyone. An administrator should use `sudo` **for the specific task**, not stay logged in as root.

## Why it matters for defenders
- Overly open permissions are a common weakness.
- Unexpected use of `sudo` in logs is worth reading carefully.
- On a real system, change permissions only when you are authorised and understand the effect.
MD],
                ['key' => 'lnx-processes-ps', 'title' => 'Processes: ps', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
A **process** is a running program. `ps` lists processes.

```
$ ps
PID  USER     COMMAND
1    root     init
220  root     sshd
455  trainee  bash
871  www-data nginx
902  unknown  upd4te-helper
```

Columns: **PID** (process number), **USER** (whose permissions it runs with), **COMMAND** (what is running).

## What an analyst notices
- Each process has an owner. A web server running as `root` instead of a limited user is a concern.
- Names that look odd, copy a real service badly, or run from unusual places deserve a closer look.

## Exercise
In the fictional list above, which entry would you look at first and why? **Answer:** `upd4te-helper`, which runs as an unfamiliar user with a name that imitates a legitimate update tool. That does not prove it is malicious; it tells you where to investigate next, for example who started it and when.
MD],
                ['key' => 'lnx-check-users-permissions', 'title' => 'Module check: Users, permissions and processes', 'kind' => 'knowledge_check', 'minutes' => 10, 'check' => [
                    Q::s('Which command shows which user you are?', ['whoami', 'pwd', 'ls', 'ps'], 0),
                    Q::s('In the permissions r-xr-x---, what can the group do?', ['Read and run the file but not change it', 'Read, write and run it', 'Nothing at all', 'Only write to it'], 0),
                    Q::s('The permissions -rw-r--r-- mean the owner can...', ['Read and write the file', 'Only run the file', 'Read, write and run the file', 'Do nothing'], 0),
                    Q::t('The principle of least privilege also applies to file permissions.', true),
                    Q::s('Which command lists running processes?', ['ps', 'pwd', 'id', 'head'], 0),
                ]],
            ],
        ],
        [
            'key' => 'capstone', 'no_check' => true, 'title' => 'Capstone: answer questions from logs', 'summary' => 'Put it all together on a fictional log.',
            'lessons' => [
                ['key' => 'lnx-capstone-log-trove', 'title' => 'Guided investigation: the NEXUS log trove', 'kind' => 'guided_exercise', 'minutes' => 30, 'body' => <<<'MD'
Maya hands you a fictional `auth.log` with a few hundred lines and five questions. Use **only** the commands you have learned. Work step by step and **save your findings** as you go.

```
09:10:11 FAILED dcarter 203.0.113.50
...
```

## Questions
1. How many lines are in the log?
2. How many are failures?
3. Which source address appears most among the failures?
4. Which accounts had failures?
5. What were the first and last failure times?

## Approach
- **1:** `wc -l auth.log`
- **2:** `grep -c FAILED auth.log`
- **3:** `grep FAILED auth.log | cut -d' ' -f4 | sort | uniq -c | sort -rn | head -n 1` (check the field number against the real layout first)
- **4:** `grep FAILED auth.log | cut -d' ' -f3 | sort -u`
- **5:** `grep FAILED auth.log | head -n 1` and `grep FAILED auth.log | tail -n 1`

## Save and report
Redirect each answer into a findings file with `>>`, for example:
```
echo "Failures: 17" >> findings.txt
```
Finish with one paragraph: what happened, how you know, what you would check next. Evidence first, conclusions second.

Because every log differs, **check your field numbers** against a few real lines; assuming the layout is the most common mistake.
MD],
                ['key' => 'lnx-reflect-and-next-steps', 'title' => 'Reflect and next steps', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
You can now:

- Move around a file system and read files.
- Search and filter text with `grep`, `cut`, `sort`, `uniq` and `wc`.
- Combine commands with pipes and save results with redirection.
- Read permissions and describe why least privilege matters.

## Keep practising
- The ZERO//DAY game terminal uses these skills in every incident.
- **Cybersecurity Foundations** explains the reasons behind what you are searching for: accounts, phishing, logs and incidents.

## Remember
Everything here ran in a **simulation**. On real systems, work only where you are **authorised**, preserve evidence, and write down what you did. Good analysts are careful before they are fast.
MD],
            ],
        ],
    ],
    'final' => [
        'key' => 'linux-command-line-final', 'title' => 'Linux and Command Line - Final assessment (draft)', 'pass_percent' => 70, 'max_attempts' => 3,
        'questions' => [
            Q::s('Which command prints your present working directory?', ['pwd', 'ls', 'whoami', 'cat'], 0),
            Q::s('You are in /home/trainee. Which command reads logs/auth.log using a relative path?', ['cat logs/auth.log', 'cat /logs/auth.log', 'cat ../logs/auth.log', 'cat auth.log/logs'], 0),
            Q::s('Which option makes ls show hidden files?', ['-a', '-l', '-h', '-z'], 0),
            Q::t('The shell expands wildcards such as * before the command runs.', true),
            Q::s('The sample file auth.log contains: "09:01 OK alice", "09:02 FAILED bob", "09:03 FAILED bob", "09:04 OK alice", "09:05 FAILED carol". What does grep FAILED auth.log | wc -l print?', ['3', '2', '5', '1'], 0),
            Q::s('Using the same five-line auth.log, what does grep -v FAILED auth.log | wc -l print?', ['2', '3', '5', '0'], 0),
            Q::s('Using the same file, what does grep bob auth.log | head -n 1 print?', ['09:02 FAILED bob', '09:03 FAILED bob', '09:01 OK alice', 'Both bob lines'], 0),
            Q::s('Using the same file, what does tail -n 1 auth.log print?', ['09:05 FAILED carol', '09:01 OK alice', '09:04 OK alice', 'The whole file'], 0),
            Q::s('Using the same file, what does grep -c OK auth.log print?', ['2', '3', '5', 'The two OK lines'], 0),
            Q::s('Which pipeline counts how many times each value appears in a file called names.txt?', ['sort names.txt | uniq -c', 'uniq -c names.txt | sort', 'cat names.txt > uniq -c', 'wc -c names.txt | uniq'], 0),
            Q::s('Which command prints the second comma-separated field of each line in data.csv?', ['cut -d, -f2 data.csv', 'cut -f2 -d data.csv,', 'grep 2 data.csv', 'head -n 2 data.csv'], 0),
            Q::m('Which of these send output somewhere other than the screen?', ['>', '>>', '|', 'pwd'], [0, 1, 2]),
            Q::s('echo "one" > notes.txt is run, then echo "two" > notes.txt. What does notes.txt contain?', ['two', 'one', 'one and two', 'Nothing'], 0),
            Q::s('A pipeline prints a surprising result. What is the best next step?', ['Run it one stage at a time', 'Delete the input file', 'Run it again hoping it changes', 'Use more pipes'], 0),
            Q::s('What does the permission string -rw-r----- allow the group to do?', ['Read the file only', 'Read and write the file', 'Run the file', 'Nothing'], 0),
            Q::t('A web server that must only read a configuration file should be given write permission to it by everyone.', false),
            Q::s('Which command tells you which groups your account belongs to?', ['id', 'ps', 'pwd', 'tail'], 0),
            Q::s('In a ps listing, which feature is most worth a closer look?', ['An unfamiliar process name imitating a legitimate tool under an odd user', 'A process named init owned by root', 'Your own shell', 'A process with a low PID number'], 0),
            Q::t('Before using a command that deletes with a wildcard, it is wise to list the same pattern first.', true),
            Q::x('Which command counts the lines of its input? Give the command with its option (for example, wc -x).', ['wc -l']),
        ],
    ],
];
