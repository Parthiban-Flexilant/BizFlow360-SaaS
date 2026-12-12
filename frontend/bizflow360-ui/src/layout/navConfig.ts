import type { NavSection } from '../types';

export const navSections: NavSection[] = [
  {
    title: 'Workspace',
    items: [
      {
        label: 'Dashboard',
        path: '/',
        iconName: 'LayoutDashboard',
      },
      {
        label: 'Organizations',
        path: '/organizations',
        iconName: 'Building2',
      },
      {
        label: 'Branches',
        path: '/branches',
        iconName: 'GitBranch',
      },
      {
        label: 'Workspace Admin',
        path: '/workspace-admin',
        iconName: 'Shield',
      },
      {
        label: 'Settings',
        path: '/settings',
        iconName: 'Settings',
      },
    ],
  },
  {
    title: 'Business Modules',
    items: [
      {
        label: 'Garage Management',
        path: '/garage',
        iconName: 'Wrench',
      },
      {
        label: 'Garage Workshop Pro',
        path: '/garage/workshop',
        iconName: 'Wrench',
      },
      {
        label: 'Customers',
        path: '/customers',
        iconName: 'Users',
      },
      {
        label: 'Inventory',
        path: '/inventory',
        iconName: 'Package',
      },
      {
        label: 'Purchase',
        path: '/purchase',
        iconName: 'Package',
      },
      {
        label: 'Sales & POS',
        path: '/sales',
        iconName: 'BarChart3',
      },
      {
        label: 'CRM',
        path: '/crm',
        iconName: 'Users',
      },
      {
        label: 'Appointments',
        path: '/appointments',
        iconName: 'Calendar',
      },
      {
        label: 'Accounting',
        path: '/accounting',
        iconName: 'BarChart3',
      },
      {
        label: 'HR & Payroll',
        path: '/hr',
        iconName: 'UserCheck',
      },
      {
        label: 'Projects',
        path: '/projects',
        iconName: 'BookOpen',
      },
      {
        label: 'Documents',
        path: '/documents',
        iconName: 'BookMarked',
      },
      {
        label: 'Reports',
        path: '/reports',
        iconName: 'BarChart3',
      },
      {
        label: 'Operations Pro & Search',
        path: '/operations-pro',
        iconName: 'Layers',
      },
    ],
  },
  {
    title: 'Tuition Centre',
    items: [
      {
        label: 'Tuition Dashboard',
        path: '/tuition',
        iconName: 'BarChart3',
      },
      {
        label: 'Students',
        path: '/tuition/students',
        iconName: 'GraduationCap',
      },
      {
        label: 'Guardians',
        path: '/tuition/guardians',
        iconName: 'Users',
      },
      {
        label: 'Courses',
        path: '/tuition/courses',
        iconName: 'BookOpen',
      },
      {
        label: 'Subjects',
        path: '/tuition/subjects',
        iconName: 'BookMarked',
      },
      {
        label: 'Teachers',
        path: '/tuition/teachers',
        iconName: 'UserCheck',
      },
      {
        label: 'Batches',
        path: '/tuition/batches',
        iconName: 'Layers',
      },
      {
        label: 'Enrollments',
        path: '/tuition/enrollments',
        iconName: 'ClipboardList',
      },
      {
        label: 'Attendance',
        path: '/tuition/attendance',
        iconName: 'CalendarCheck',
      },
      {
        label: 'Fees & Invoices',
        path: '/tuition/fees',
        iconName: 'Receipt',
      },
      {
        label: 'Payments',
        path: '/tuition/payments',
        iconName: 'CreditCard',
      },
      {
        label: 'Exams & Results',
        path: '/tuition/exams',
        iconName: 'Award',
      },
      {
        label: 'Notices',
        path: '/tuition/notices',
        iconName: 'ClipboardList',
      },
      {
        label: 'Institute Profile',
        path: '/tuition/institute-profile',
        iconName: 'Building2',
      },
      {
        label: 'Tuition Reports',
        path: '/tuition/reports',
        iconName: 'BarChart3',
      },
      {
        label: 'Master Settings',
        path: '/tuition/masters',
        iconName: 'Sliders',
      },
    ],
  },
];
