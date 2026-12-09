import { BookOpen } from 'lucide-react'
import { NavLink } from 'react-router-dom'
import { Badge } from '../../components/ui/Badge'
import { Card } from '../../components/ui/Card'
import { PageHeader } from '../../components/ui/PageHeader'
import { EmptyState, ErrorState, LoadingState } from '../../components/ui/States'
import { countTopics, usePublishedSyllabus } from '../syllabus/usePublishedSyllabus'

export function SubjectsPage() {
  const syllabus = usePublishedSyllabus()

  return (
    <>
      <PageHeader title="Subjects" description="Subjects in the published syllabus, grouped by exam stage. Topic counts are counted from the published topic list." />

      {syllabus.loading && <LoadingState label="Loading subjects..." />}
      {syllabus.error && <ErrorState title="Unable to load subjects" description={syllabus.error} />}
      {!syllabus.loading && !syllabus.error && syllabus.data.length === 0 && (
        <Card><EmptyState title="No published syllabus yet" description="Subjects appear here once a syllabus version is published." /></Card>
      )}

      <div className="space-y-8">
        {syllabus.data.map(({ version, subjects }) => (
          <section key={version.id} aria-labelledby={`version-${version.id}`}>
            <div className="mb-3 flex flex-wrap items-center gap-2">
              <h2 id={`version-${version.id}`} className="text-lg font-semibold">{version.stageName}</h2>
              <Badge tone="neutral">{version.versionLabel}</Badge>
              {version.trackCode !== 'Common' && <Badge tone="info">{version.trackCode}</Badge>}
              {version.coverage === 'OutlineOnly' && <Badge tone="warning">Outline only</Badge>}
            </div>
            {subjects.length === 0 ? (
              <Card><EmptyState title="No subjects in this version" description="This published version has no subjects assigned yet." /></Card>
            ) : (
              <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
                {subjects.map((subject) => {
                  const topics = countTopics(subject.items)
                  return (
                    <NavLink key={subject.id} to="/syllabus">
                      <Card className="group p-5">
                        <div className="flex items-center gap-3">
                          <div className="grid h-10 w-10 place-items-center rounded-lg bg-emerald-50 text-emerald-700 dark:bg-emerald-500/10 dark:text-emerald-300"><BookOpen className="h-5 w-5" /></div>
                          <div className="min-w-0">
                            <h3 className="truncate font-medium">{subject.subjectName}</h3>
                            <p className="mt-1 text-xs text-slate-500">
                              {topics > 0 ? `${topics} ${topics === 1 ? 'topic' : 'topics'}` : 'No topic list published yet'}
                              {subject.papers.length > 0 && ` · ${subject.papers.length} ${subject.papers.length === 1 ? 'paper' : 'papers'}`}
                              {subject.marks !== null && ` · ${subject.marks} marks`}
                            </p>
                          </div>
                        </div>
                      </Card>
                    </NavLink>
                  )
                })}
              </div>
            )}
          </section>
        ))}
      </div>
    </>
  )
}
