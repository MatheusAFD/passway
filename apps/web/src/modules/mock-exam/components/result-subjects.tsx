import type { MockExamResultResponse } from '@repo/api-types'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@repo/ui/components/table'

interface ResultSubjectsProps {
  subjects: MockExamResultResponse['subjects']
}

export function ResultSubjects({ subjects }: ResultSubjectsProps) {
  return (
    <Card>
      <CardHeader>
        <h2 className="font-semibold">Por matéria</h2>
      </CardHeader>
      <CardContent>
        <Table className="max-sm:[&_:is(td,th)]:px-1">
          <TableHeader>
            <TableRow>
              <TableHead>Matéria</TableHead>
              <TableHead className="text-right">Certas</TableHead>
              <TableHead className="text-right">Erradas</TableHead>
              <TableHead className="whitespace-normal text-right">Em branco</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {subjects.map((subject) => (
              <TableRow key={subject.name}>
                <TableCell className="whitespace-normal">{subject.name}</TableCell>
                <TableCell className="text-right tabular-nums">{subject.correct}</TableCell>
                <TableCell className="text-right tabular-nums">{subject.wrong}</TableCell>
                <TableCell className="text-right tabular-nums">{subject.blank}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </CardContent>
    </Card>
  )
}
