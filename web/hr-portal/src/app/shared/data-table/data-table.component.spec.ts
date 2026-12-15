import { fireEvent, render, screen } from '@testing-library/angular';
import { DataTableColumn, DataTableComponent } from './data-table.component';

interface SampleRow {
  jobCode: string;
  title: string;
  department: string;
  location: string;
}

const COLUMNS: DataTableColumn<SampleRow>[] = [
  { key: 'jobCode', label: 'JOB CODE', isCode: true, sortable: true, filterable: true, groupable: false },
  { key: 'title', label: 'JOB TITLE', sortable: true, filterable: true, groupable: true },
  { key: 'department', label: 'DEPARTMENT', sortable: true, filterable: true, groupable: true },
  { key: 'location', label: 'LOCATION', sortable: true, filterable: true, groupable: true },
];

const ROWS: SampleRow[] = [
  { jobCode: 'JOB0001', title: 'Support Executive', department: 'Quality', location: 'Vadodara' },
  { jobCode: 'JOB0002', title: 'Sales Manager', department: 'Sales', location: 'Pune' },
  { jobCode: 'JOB0003', title: 'Senior .NET Developer', department: 'Engineering', location: 'Ahmedabad' },
  { jobCode: 'JOB0004', title: 'QA Engineer', department: 'Engineering', location: 'Ahmedabad' },
];

describe('DataTableComponent (TC-UI-01, FR-UI-02)', () => {
  it('Should_RenderHeadersFilterRowAndPagination_When_DataProvided', async () => {
    await render(DataTableComponent<SampleRow>, {
      inputs: {
        columns: COLUMNS,
        rows: ROWS,
        pageSize: 2,
      },
    });

    expect(screen.getByText('JOB CODE')).toBeTruthy();
    expect(screen.getByText('JOB0001')).toBeTruthy();
    expect(screen.getByText('JOB0002')).toBeTruthy();
    expect(screen.queryByText('JOB0003')).toBeNull();
    expect(screen.getByText('Showing 1 to 2 of 4')).toBeTruthy();

    fireEvent.click(screen.getByRole('button', { name: 'Next page' }));
    expect(screen.getByText('JOB0003')).toBeTruthy();
    expect(screen.getByText('Showing 3 to 4 of 4')).toBeTruthy();
  });

  it('Should_FilterRowsByColumnFilterRowAndHeaderMenu_When_InputsChanged', async () => {
    await render(DataTableComponent<SampleRow>, {
      inputs: {
        columns: COLUMNS,
        rows: ROWS,
      },
    });

    const deptFilter = screen.getByLabelText('Filter DEPARTMENT');
    fireEvent.input(deptFilter, { target: { value: 'Engineering' } });

    expect(screen.getByText('JOB0003')).toBeTruthy();
    expect(screen.getByText('JOB0004')).toBeTruthy();
    expect(screen.queryByText('JOB0001')).toBeNull();

    // Header funnel filter menu
    fireEvent.click(screen.getByRole('button', { name: 'Open filter menu for JOB TITLE' }));
    const operatorSelect = screen.getByLabelText('Filter operator for JOB TITLE');
    fireEvent.change(operatorSelect, { target: { value: 'startsWith' } });
    const menuInput = screen.getByLabelText('Filter value for JOB TITLE');
    fireEvent.input(menuInput, { target: { value: 'QA' } });

    expect(screen.getByText('JOB0004')).toBeTruthy();
    expect(screen.queryByText('JOB0003')).toBeNull();
  });

  it('Should_SortGroupToggleColumnsAndBuildCsv_When_Interacted', async () => {
    const { fixture } = await render(DataTableComponent<SampleRow>, {
      inputs: {
        columns: COLUMNS,
        rows: ROWS,
      },
    });

    // Sort descending by JOB CODE
    const codeSortBtn = screen.getByRole('button', { name: 'Sort by JOB CODE' });
    fireEvent.click(codeSortBtn);
    fireEvent.click(codeSortBtn);
    const firstCodeCell = document.querySelector('tbody tr td');
    expect(firstCodeCell?.textContent?.trim()).toBe('JOB0004');

    // Column chooser hides LOCATION
    fireEvent.click(screen.getByRole('button', { name: 'Column chooser' }));
    const locCheckbox = screen.getByLabelText('LOCATION');
    fireEvent.click(locCheckbox);
    expect(screen.queryByText('Ahmedabad')).toBeNull();

    // Group by DEPARTMENT
    const component = fixture.componentInstance;
    component.setGroupBy('department');
    fixture.detectChanges();
    expect(screen.getByText(/Engineering \(2\)/)).toBeTruthy();

    // CSV export builds expected filtered rows
    const csv = component.buildCsv();
    expect(csv).toContain('JOB CODE,JOB TITLE,DEPARTMENT');
    expect(csv).toContain('JOB0003,Senior .NET Developer,Engineering');
  });
});
