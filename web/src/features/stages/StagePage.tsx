import { useEffect, useState } from 'react'
import { ArrowRight } from 'lucide-react'
import { NavLink } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { StatTile } from '../../components/charts/SimpleCharts'
import { Card } from '../../components/ui/Card'
import { PageHeader } from '../../components/ui/PageHeader'
import { EmptyState, ErrorState, LoadingState } from '../../components/ui/States'
import { plannerApi, type ProgressOverview } from '../../services/planner'
import { errorMessage, formatMinutes } from '../planner/plannerFormat'
import { countTopics, usePublishedSyllabus } from '../syllabus/usePublishedSyllabus'

type Stage = 'Preliminary' | 'Written' | 'Viva'

const tools: Record<Stage, { label: string; detail: string; href: string }[]> = {
  Preliminary: [
    { label: 'Question bank', detail: 'Published MCQs by subject and topic', href: '/questions' },
    { label: 'MCQ practice', detail: 'Topic practice and timed mock exams', href: '/practice' },
    { label: 'Attempt history', detail: 'Review your earlier attempts', href: '/practice/history' },
    { label: 'MCQ performance', detail: 'Accuracy and weak-topic analysis', href: '/practice/analytics' },
  ],
  Written: [
    { label: 'Written preparation', detail: 'Questions, model answers and the writing workspace', href: '/written' },
    { label: 'My answers', detail: 'Drafts and submissions', href: '/written/answers' },
    { label: 'Study notes', detail: 'Your written-exam notes', href: '/written/notes' },
  ],
  Viva: [
    { label: 'Viva preparation', detail: 'Questions, categories and mock sessions', href: '/viva' },
    { label: 'Viva history', detail: 'Your earlier mock sessions', href: '/viva/history' },
  ],
}

export function StagePage({ stage }: { stage: Stage }) {
  const { accessToken } = useAuth()
  const syllabus = usePublishedSyllabus(stage)
  const [progress, setProgress] = useState<{ token: string; overview?: ProgressOverview; error?: string } | null>(null)

  useEffect(() => {
    if (!accessToken) return
    let alive = true
    plannerApi.getProgress(accessToken)
      .then((overview) => alive && setProgress({ token: accessToken, overview }))
      .catch((reason: unknown) => alive && setProgress({ token: accessToken, error: errorMessage(reason, 'Unable to load your progress.') }))
    return () => { alive = false }
  }, [accessToken])

  const myProgress = accessToken && progress?.token === accessToken ? progress : null
  const stageProgress = myProgress?.overview?.stages
    .filter((entry) => entry.stageCode === stage)
    .sort((a, b) => b.totalTopics - a.totalTopics)[0]
  const studyMinutes = stageProgress?.subjects.reduce((sum, subject) => sum + subject.studyMinutes, 0) ?? 0
  const practice = myProgress?.overview?.practice

  const primary = syllabus.data[0]
  const subjectCount = primary?.version.subjectCount ?? 0
  const topicCount = primary ? primary.subjects.reduce((sum, subject) => sum + countTopics(subject.items), 0) : 0

  return (
    <>
      <PageHeader
        title={`${stage} Preparation`}
        description="Figures come from the published syllabus and your own activity."
        action={<NavLink to="/syllabus" className="inline-flex h-10 items-center rounded-lg border border-slate-200 bg-white px-4 text-sm font-medium text-slate-700 hover:bg-slate-50 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-200 dark:hover:bg-slate-800">View syllabus</NavLink>}
      />

      {syllabus.loading && <LoadingState label="Loading the published syllabus..." />}
      {syllabus.error && <ErrorState title="Unable to load the syllabus" description={syllabus.error} />}
      {!syllabus.loading && !syllabus.error && !primary && (
        <Card><EmptyState title="No published syllabus yet" description={`A published ${stage.toLowerCase()} syllabus has not been added. Content managers publish it from the syllabus administration page.`} /></Card>
      )}

      {primary && (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <StatTile label="Syllabus version" value={primary.version.versionLabel} detail={primary.version.coverage === 'OutlineOnly' ? 'Outline only: detailed topics not yet published' : 'Includes topic details'} />
          <StatTile label="Subjects" value={subjectCount} />
          <StatTile label="Topics" value={topicCount} detail={topicCount === 0 ? 'No topic breakdown published yet' : undefined} />
          {!accessToken && <StatTile label="Your progress" value="—" detail="Sign in to track your progress" />}
          {accessToken && !myProgress && <StatTile label="Your progress" value="…" detail="Loading" />}
          {myProgress?.error && <StatTile label="Your progress" value="—" detail={myProgress.error} />}
          {stageProgress && <StatTile label="Your progress" value={`${stageProgress.percent}%`} detail={`${stageProgress.completedTopics} of ${stageProgress.totalTopics} topics completed`} />}
          {myProgress?.overview && !stageProgress && <StatTile label="Your progress" value="—" detail="No trackable topics yet" />}
        </div>
      )}

      {myProgress?.overview && stageProgress && (
        <div className="mt-4 grid gap-4 sm:grid-cols-2">
          <StatTile label="Study time" value={formatMinutes(studyMinutes)} detail={`Recorded against ${stage} subjects`} />
          {stage === 'Preliminary' && practice && (
            <StatTile
              label="MCQ practice"
              value={practice.mcqAnswered}
              detail={practice.mcqAccuracyPercent === null ? 'Questions answered' : `Questions answered · ${practice.mcqAccuracyPercent}% accuracy`}
            />
          )}
        </div>
      )}

      <div className="mt-6 grid gap-4 sm:grid-cols-2">
        {tools[stage].map((tool) => (
          <NavLink key={tool.href} to={tool.href}>
            <Card className="group p-5">
              <div className="flex items-center justify-between">
                <div><h2 className="font-medium">{tool.label}</h2><p className="mt-1 text-sm text-slate-500">{tool.detail}</p></div>
                <ArrowRight className="h-4 w-4 text-slate-400 transition group-hover:translate-x-1 group-hover:text-emerald-600" />
              </div>
            </Card>
          </NavLink>
        ))}
      </div>
    </>
  )
}
