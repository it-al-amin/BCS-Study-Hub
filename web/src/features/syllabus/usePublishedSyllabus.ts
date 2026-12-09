import { useEffect, useState } from 'react'
import { syllabusApi, type SyllabusItem, type SyllabusSubject, type SyllabusVersion } from '../../services/syllabus'
import { errorMessage } from '../planner/plannerFormat'

export interface PublishedSyllabus {
  version: SyllabusVersion
  subjects: SyllabusSubject[]
}

/** Topics and subtopics under the given items. Chapters are containers and are not counted. */
export function countTopics(items: SyllabusItem[]): number {
  return items.reduce((total, item) => total + (item.kind === 'Chapter' ? 0 : 1) + countTopics(item.children), 0)
}

/**
 * Loads the published syllabus (versions and their subject trees) from the existing public endpoints.
 * Pass a stage code to limit it to one stage.
 */
export function usePublishedSyllabus(stageCode?: string) {
  const key = stageCode ?? 'all'
  const [result, setResult] = useState<{ key: string; data?: PublishedSyllabus[]; error?: string } | null>(null)

  useEffect(() => {
    let alive = true
    syllabusApi.getVersions({ stageCode, pageSize: 20 })
      .then((page) => Promise.all(page.items.map(async (version) => ({ version, subjects: (await syllabusApi.getTree(version.id)).subjects }))))
      .then((data) => alive && setResult({ key, data }))
      .catch((reason: unknown) => alive && setResult({ key, error: errorMessage(reason, 'Unable to load the syllabus.') }))
    return () => { alive = false }
  }, [key, stageCode])

  const current = result?.key === key ? result : null
  return { loading: current === null, error: current?.error ?? null, data: current?.data ?? [] }
}
