@{
    Host = 'github.com'
    Owner = 'thiagopabreu'
    Repository = 'fable-tower'
    ProjectNumber = 1
    ProjectId = 'PVT_kwHOAtdYOM4Bu9BT'
    ProjectName = 'Fable Tower - Development'
    ProjectUrl = 'https://github.com/users/thiagopabreu/projects/1'
    Fields = @{
        'Status' = @{ Type = 'SINGLE_SELECT'; Options = @('Backlog', 'Ready', 'In Progress', 'In Review', 'Awaiting Approval', 'Blocked', 'Done', 'Cancelled') }
        'Priority' = @{ Type = 'SINGLE_SELECT'; Options = @('P0', 'P1', 'P2', 'P3') }
        'Agent' = @{ Type = 'SINGLE_SELECT'; Options = @('Architect', 'Developer', 'Game Designer', 'Artist', 'Animator', 'Reviewer', 'Project Manager') }
        'Department' = @{ Type = 'SINGLE_SELECT'; Options = @('Engineering', 'Art', 'Design', 'QA', 'Management') }
        'Complexity' = @{ Type = 'SINGLE_SELECT'; Options = @('XS', 'S', 'M', 'L', 'XL') }
        'Autonomy' = @{ Type = 'SINGLE_SELECT'; Options = @('Autonomous', 'Supervised', 'Manual') }
        'Risk' = @{ Type = 'SINGLE_SELECT'; Options = @('Low', 'Medium', 'High') }
        'Attempts' = @{ Type = 'NUMBER' }
        'Execution ID' = @{ Type = 'TEXT' }
        'Start Date' = @{ Type = 'DATE' }
        'Target Date' = @{ Type = 'DATE' }
    }
    NativeFields = @{
        'Labels' = 'LABELS'
        'Milestone' = 'MILESTONE'
        'Parent issue' = 'PARENT_ISSUE'
        'Linked pull requests' = 'LINKED_PULL_REQUESTS'
    }
}
