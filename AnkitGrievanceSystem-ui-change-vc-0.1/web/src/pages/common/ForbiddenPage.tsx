import { ShieldX } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { LanguageToggle } from '../../components/LanguageToggle';
import { Button, Card } from '../../components/ui';
export function ForbiddenPage() {
  const navigate = useNavigate();
  return (
    <div className="relative mx-auto flex min-h-[70vh] max-w-xl items-center">
      <div className="fixed right-4 top-4 z-50">
        <LanguageToggle />
      </div>
      <Card className="w-full text-center">
        <ShieldX className="mx-auto text-danger" size={44} />
        <h1 className="mt-4 text-2xl font-bold text-text">Access not permitted</h1>
        <p className="mt-2 text-text-muted">Your account does not have the permission required for this page or action. Contact an administrator if your responsibilities have changed.</p>
        <Button className="mt-5" onClick={() => navigate('/department/dashboard')}>
          Go to dashboard
        </Button>
      </Card>
    </div>
  );
}
