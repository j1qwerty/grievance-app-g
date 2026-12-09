import { MapPinOff } from 'lucide-react';
import { Link } from 'react-router-dom';
import { LanguageToggle } from '../../components/LanguageToggle';
import { Button, Card } from '../../components/ui';
export function NotFoundPage() {
  return (
    <div className="relative mx-auto flex min-h-[70vh] max-w-xl items-center">
      <div className="fixed right-4 top-4 z-50">
        <LanguageToggle />
      </div>
      <Card className="w-full text-center">
        <MapPinOff className="mx-auto text-text-muted" size={44} />
        <h1 className="mt-4 text-2xl font-bold text-text">Page not found</h1>
        <p className="mt-2 text-text-muted">The page may have moved, or the address may be incorrect.</p>
        <Link to="/public">
          <Button className="mt-5">Return home</Button>
        </Link>
      </Card>
    </div>
  );
}
