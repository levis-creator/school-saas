import type { StudentsGateway } from '~/features/students/application/ports'
import type { ClassListItem } from '~/features/students/domain/types'

export type ListClassesUseCase = () => Promise<ClassListItem[]>

// Orders classes by level then name so the filter dropdown reads naturally
// (e.g. "Grade 4 A", "Grade 4 B", "Grade 5 A"). The backend already orders
// this way; we re-sort defensively so the UI doesn't depend on it.
export function createListClassesUseCase(gateway: StudentsGateway): ListClassesUseCase {
  return async () => {
    const classes = await gateway.listClasses()
    return [...classes].sort((a, b) =>
      a.level.localeCompare(b.level) || a.name.localeCompare(b.name))
  }
}
