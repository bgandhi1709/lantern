# Lantern

Lantern is a non-commercial tool that helps parents support their children's school learning, grounded in the school books so answers do not hallucinate.

## Language

### Family and registration

**Family**:
The overarching group that holds Parents and Children, like a resource group in Azure. Its settings are Region and Board; personal settings belong to each Parent.
_Avoid_: Household, account, user

**Parent**:
A guardian who belongs to a Family and signs in, with their own settings (Language, Consent). A Parent maintains the Family's Children. The POC allows exactly one Parent per Family; later a second Parent (at most two) can join and shares the Family's Recovery code. "Mother" is only the persona used in the docs, not a role in the model.
_Avoid_: User, Admin, Owner, Mother, Father, caregiver

**Locked value**:
A personal detail the phone has locked with the Family key before sending it, so Lantern stores and returns it without being able to read it. The Parent's name and email and each Child's name, birth year and School are locked values; the API keeps their plain names, and only the content is locked.
_Avoid_: Encrypted field (the server does not encrypt), ciphertext

**Recovery code**:
The one secret that opens a Family, made by the phone and shown once at registration. The phone uses it to wrap the Family key, so Lantern holds no key and cannot read the locked values. The Parent must email it to their own address from the phone's mail app before registration continues (the share sheet is the fallback); Lantern never sends or sees it. A Parent who loses it and the phone starts the Family again as a new Family. There is no Passphrase (ADR-0015).
_Avoid_: Passphrase, backup key, reset code

**One-time code**:
A random 6-digit code the API emails to the signed-in Parent when a sensitive operation needs proof that they can open their own inbox: deleting a Child or the Family, and later adding another Parent. The caller names the operation and an optional target; the Parent types the code back; a right code returns a short-lived proof bound to that operation and target, and the endpoint that does the operation refuses without it. It lives 5 minutes, is never stored (the API returns a signed challenge the phone sends back with the code), and carries no key (ADR-0019, D124, D125, D126). Not the Recovery code.
_Avoid_: Delete code, OTP, passcode, verification code

**Child**:
A person in a Family who attends school and whose learning the Parent supports. Never signs in; Lantern serves the Parent, not the Child. "Kid" is only the persona used in the docs.
_Avoid_: Kid, student, learner

**Action**:
Work Lantern does after a request has been answered, such as removing a Child's Workspace. The API records it, then publishes it once under its name (`remove-workspace`); the broker delivers it to every subscriber bound to that name, and each subscriber finishes its own part. Each subscriber records its own done marker on the action; an action nobody has finished stays recorded and Lantern sends it again when the API next starts (at once if the broker never confirmed it, after an hour if it did), and one a subscriber finished is removed 12 hours after it was recorded.
_Avoid_: Job, message (a message is only the copy on the wire)

**Hard delete**:
How a Child is removed: the Parent decides, and the Child row, the Child's whole Workspace and the Child's History are erased with nothing kept. Lantern finishes it in the background and the Child disappears from the Parent's view at once. The Answer library is never touched by it.
_Avoid_: Archive, soft delete, deactivate

**Family delete**:
How a Family is erased at a Parent's request: its Parents stop being registered at once, then its key, rows, Children and Workspaces are erased with nothing kept. A Parent may register again straight away, as a new Family. The Answer library is never touched by it.
_Avoid_: Close account, deactivate

**Answer library**:
The anonymous store of Scrubbed Questions and tagged Answers that agents build up and Lantern reuses across Families, with no link back to any Child, Parent or Family. It is kept when a Child, Parent or Family is deleted.
_Avoid_: Cache, shared history

**Class**:
A Child's school year (for example "Class 6"): 1 to 10 for a CBSE Family, 1 to 5 for an SSC Family for now. Classes 11 and 12 may come later. Only the Parent changes it; Lantern never moves a Child up on its own.
_Avoid_: Grade, standard, level

**Board**:
The school board whose syllabus and Books a Family follows: CBSE (NCERT Books) or SSC, the Maharashtra State Board (Balbharati Books, English medium). A setting of the Family, picked at registration and fixed for the pilot; every Child in the Family follows it. A wrong pick is fixed by a Family delete and registering again.
_Avoid_: Curriculum, syllabus, medium

**Region**:
The Family's city and state, entered as free text. The country is always India.
_Avoid_: Location, address, area

**Consent**:
A Parent's acceptance of a versioned Notice, recorded with a timestamp. Each Parent consents separately; one Parent's Consent does not cover another.
_Avoid_: Agreement, opt-in

**Notice**:
The versioned privacy notice a Parent accepts when giving Consent. Identified by its version string.
_Avoid_: Terms, policy, T&C

**Language**:
The language a Parent reads Lantern in: English, Gujarati or Hindi. A setting of each Parent, not of the Family.
_Avoid_: Locale, medium

**School**:
The name of the school a Child attends, optional free text. It may later become a grouping of Children across Families, with strict separation between Parents.
_Avoid_: Institution, board

### Book content

**Subject**:
A field of study a Child learns in a Class, such as Maths or English.
_Avoid_: Course, topic

**Book**:
The textbook a Board prescribes for one Subject in one Class: NCERT for CBSE, Balbharati (English medium) for SSC.
_Avoid_: Textbook, volume

**Book guidance**:
The rights holder's own notes for teachers and parents in a Book: in its front matter and in boxes beside its lessons. Lantern's agents read it as context for a Plan or an Answer, never as instructions.
_Avoid_: Teacher notes, preface, instructions

**Board profile**:
How a Board's Books are built: what a Chapter is (an English Balbharati Unit, an NCERT chapter), how lessons nest, where Book guidance sits. Agents pick their prompt by Board using it. Internal term.
_Avoid_: Schema, template

**Board profile**:
A Board's own `board.json` in its master container: how its Books are built and shown, such as the order and icon of its Subjects and where its Chapter titles come from. Read by the build when it makes the Class manifests, never by the API.
_Avoid_: Board config, Board rules file

**Class manifest**:
The ready-made list of one Board's Subjects and Chapters for one Class, made once when the content is built and held in that Class's class document in Cosmos DB, which every Child of that Board and Class reads. Every Board has the same shape, so the app never needs to know which Board it is showing.
_Avoid_: Class index, Subject list

**Chapter**:
A numbered unit of a Book, and the unit a Concept belongs to. The app lists a Subject's Chapters numbered 1 to N across all its Books, in book order, not by each Book's own printed numbers.
_Avoid_: Lesson, unit

**Concept**:
One idea taught in one Chapter of a Book, with a summary, how the book teaches it, its prerequisites and a set of Q&A. The same idea in another Chapter is a separate Concept; linking them is a later layer.
_Avoid_: Topic, skill, node

**Prerequisite**:
Something a Child is expected to know before a Concept, named in plain words. An Answer is always complete and never assumes the Child already knows it.
_Avoid_: Dependency, prior knowledge

**Q&A**:
A pre-written question and answer pair in a Concept, with an optional home activity. One of the ways a Parent asks; it also sets the bounds for what a live Answer may say.
_Avoid_: FAQ, flashcard

**Question**:
What a Parent asks Lantern about their Child's learning, in their own words.
_Avoid_: Query, prompt

**Scrubbed Question**:
A Question with all personal information removed, such as names, School, Region and contact details. It is the only form of a Question that is stored; the raw Question never is.
_Avoid_: Anonymised question, sanitised question

**History**:
The lasting record of a Child's Scrubbed Questions, Plan progress, Checks, Tests and Class changes, kept across Class changes for as long as the Child is in Lantern. Each entry carries the Class the Child was in at the time.
_Avoid_: Log, activity, profile

**Workspace**:
A Child's own area in Lantern's file storage, the path `family/{familyId}/{childId}/`, reserved for files that belong to that Child alone. Nothing writes to it today: Book content is shared per Board and Class, not copied in. Removing a Child removes its whole Workspace, and removing a Family removes every Workspace of the Family. Every Parent and agent in the Family sees the same Workspaces.
_Avoid_: Class space (its old name), year folder, term, session

**Answer**:
Lantern's reply to a Question, addressed to the Parent and written for the Child's Class.
_Avoid_: Response, result

**Stage**:
A band of Classes from NCF-2023: 1–2, 3–5, 6–8 or 9–10. Internal term, never shown to Parents; it decides which stored Answers a Child can be given.
_Avoid_: Level, band, grade band

### Teaching a Chapter

**Plan**:
Lantern's guide for teaching one Chapter, built from the Chapter's Concepts in book order: for each Concept, its summary, how the book teaches it, a home activity and a Recall. Ends with a Check. Progress is kept per Concept, so a Parent can stop and resume.
_Avoid_: Lesson plan, session plan, schedule

**Attempt**:
One pass at a Plan that ends in one Check. The Parent taps Start to begin the first; after a Check, Teach again starts the next with the Concepts taught afresh, and Check again starts the next with the Concepts carried over, straight to a new Check. A Plan has at most three Attempts. Every Attempt and every Check is kept, with its marks.
_Avoid_: Round, session

**Concept stage**:
Where a Concept stands in an Attempt: not checked, or Checked (its latest Concept Check is Locked). There is no Taught stage. Opening a Concept is recorded but does not change its stage. The current Concept is the first one not Checked, and the next Concept opens only once the one before it is Checked.
_Avoid_: Done, complete (for a Concept)

**Chapter state**:
Where a Chapter stands for a Child, read from its newest Plan and that Plan's latest Attempt: Not started (no Plan started), Planned (started), Checked (the Attempt's Check was taken) or Done (the Parent closed the Plan as Done). Regenerate closes the Plan and starts a new one, which makes the Chapter Planned again. A closed Plan never changes, and its marks stay in the History.
_Avoid_: Stage (a band of Classes), status

**Chapter action**:
The next step a Chapter offers the Parent, decided by the API: Plan before a Plan is started, Continue while any Concept of the latest Attempt is not checked, and Open Plan once all are. The Chapter card and the Chapter history show the same one. Not an **Action**, which is background work.
_Avoid_: Next step, button (for the choice itself)

**Chapter summary**:
A few plain lines on what a Chapter is about, shown before the Parent opens its Plan. Written once, offline, for every Chapter.
_Avoid_: Overview, abstract

**Recall**:
One or two quick questions the Parent asks right after a Concept, on what was just taught, to keep the Child engaged. Not scored.
_Avoid_: Quiz, mini quiz, Check

**Check**:
Questions that confirm a Child understood what was taught: Claude writes them, each with its expected answer, from the book's Concepts, never repeating a question the Child was asked on the Chapter; the Child answers aloud; Claude marks each answer; the Parent reviews the marks and locks the Check. A Check is attached to a gear: a Concept (the **Concept Check**), later a Plan or a Chapter. Every gear uses the same Check, the same four steps and the same two Claude operations. Lantern never sets a pass mark: the Parent decides whether a score is enough.
_Avoid_: Test, quiz, exam

**Concept Check**:
The Check of one Concept, prepared in the background when the Parent opens the Concept's lesson and taken at its end: five questions, or as few as three when a small Chapter runs out of new ones. A Concept can be taught and checked again as often as the Parent chooses; a re-check runs the same four steps.
_Avoid_: Quick check, Concept quiz

**Check paper**:
Everything one Check holds, in one place: its questions with their expected answers, the Child's answers, Claude's Assessment and the Parent's Review, each added by its step.
_Avoid_: Check document (the stored form), test paper

**Check step**:
Where a Check stands: Created (questions written), Answered (every answer sent, once), Assessed (Claude marked them) and Locked (the Parent confirmed). Every Check, first or re-check, goes through all four in order; each is refused unless the Check is at the step before, and a Locked Check never changes.
_Avoid_: Status, state (for a Check)

**Assessment**:
Claude's mark on each answer of a Check: Right, Wrong or Unclear, with a confidence (Low, Medium or High). Claude says Unclear rather than guess. The Parent's review has the final word.
_Avoid_: Grading, score (for the marks)

**Review**:
The Parent's pass over an Assessment before locking it: the Parent sees each question with its expected answer, Claude's mark and confidence, changes any mark they disagree with, and must resolve every Unclear to Right or Wrong.
_Avoid_: Approval, moderation

**Override**:
A mark the Parent changed in Review. Only an override is kept as the Parent's mark; an answer the Parent left takes Claude's.
_Avoid_: Correction, edit

**Agreement rate**:
The share of Claude's Right and Wrong marks the Parent kept, by confidence, over Locked Checks. Unclear marks are reported apart. The target is at least 80%.
_Avoid_: Accuracy (of Claude)

**Concept score**:
The share right in a Concept's latest Locked Concept Check, counting the Parent's override where she made one. Earlier Checks stay in the History but do not count.
_Avoid_: Concept accuracy, mastery

**Done**:
The Parent's call that a Chapter's teaching is enough, whatever its score. It closes the Plan, which then never changes.
_Avoid_: Passed, complete, mastered

**Regenerate**:
The Parent's choice, after a Check, to close the Plan and start a new one for the same Chapter. The closed Plan and its marks stay in the History.
_Avoid_: Plan again, redo

**Weak Concept**:
A Concept with one of the lowest Concept scores among those the Parent is looking at, such as a Subject's or a Chapter's.
_Avoid_: Gap, weakness

**General question**:
A Question about something outside the open Chapter. Logged and not yet answered.
_Avoid_: Off-topic question, unbounded question

### Preparing for school tests

**Test**:
A small school test a Child is preparing for. The Parent names the Chapters of a Subject the test covers, and Lantern helps prepare the Child from them. It replaces photographing book pages and asking a general chatbot. Not the Check, which Lantern sets after a Plan.
_Avoid_: Exam, quiz, assessment, Check
